using EventBooking.BuildingBlocks.Contracts;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EventBooking.Booking.Infrastructure.Workers;

/// <summary>
/// Claims Reserved bookings whose hold expired, releases only their still-held inventory, and
/// transitions them to Expired (08-booking-service.md "Expiry worker"). Polling every 5 seconds keeps
/// well inside the "expired test reservations release within 30 seconds" target (CLAUDE.md quality
/// gates) even with the default one-minute test TTL.
/// </summary>
public sealed class ReservationExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<ReservationExpiryWorker> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExpireBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Reservation expiry sweep failed; will retry after the poll interval.");
            }

            await Task.Delay(PollInterval, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    private async Task ExpireBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var bookingRepository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
        var inventoryRepository = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var outboxWriter = scope.ServiceProvider.GetRequiredService<INotificationOutboxWriter>();

        var now = clock.UtcNow;
        var expired = await bookingRepository.GetExpiredReservedAsync(now, batchSize: 50, cancellationToken);
        if (expired.Count == 0)
        {
            return;
        }

        foreach (var booking in expired)
        {
            var ticketTypeIds = booking.Items.Select(i => i.TicketTypeId).Distinct().ToList();
            var buckets = (await inventoryRepository.GetByTicketTypesAsync(booking.EventId, ticketTypeIds, cancellationToken))
                .ToDictionary(b => b.TicketTypeId);

            foreach (var item in booking.Items)
            {
                buckets[item.TicketTypeId].ReleaseHeld(item.Quantity);
            }

            booking.MarkExpired();

            // No dedicated "BookingExpired" message type exists in CLAUDE.md's fixed notification list
            // (TicketIssued/BookingCancelled/PaymentFailed/RefundCompleted); expiry is mapped onto
            // BookingCancelled with a distinguishing reason, a documented derived decision.
            outboxWriter.Enqueue(
                NotificationMessageTypes.BookingCancelled,
                1,
                new BookingCancelledPayload(
                    booking.Id, booking.EventId, "reservation_expired", RefundRequired: false,
                    booking.Items.Select(i => new TicketLineItem(i.TicketTypeId, i.Quantity)).ToList()),
                correlationId: Guid.NewGuid(),
                idempotencyKey: $"booking-expired:{booking.Id}");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Expired {Count} reservation(s) and released their held inventory.", expired.Count);
    }
}
