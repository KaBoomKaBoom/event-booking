using System.Text.Json;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Infrastructure.Persistence;

namespace EventBooking.Booking.Infrastructure.Notifications;

/// <summary>
/// Stages a row on the current <see cref="BookingDbContext"/> change tracker; nothing is sent to
/// RabbitMQ until the surrounding command's <c>SaveChangesAsync</c> commits it alongside the aggregate
/// change it describes (outbox reliability pattern).
/// </summary>
public sealed class EfNotificationOutboxWriter(BookingDbContext dbContext) : INotificationOutboxWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Enqueue<TPayload>(string messageType, int version, TPayload payload, Guid correlationId, string idempotencyKey)
        where TPayload : notnull
    {
        dbContext.NotificationOutbox.Add(new NotificationOutboxRow
        {
            Id = Guid.NewGuid(),
            MessageType = messageType,
            Version = version,
            OccurredAt = DateTimeOffset.UtcNow,
            Producer = EventBooking.BuildingBlocks.Contracts.NotificationProducers.Booking,
            CorrelationId = correlationId,
            IdempotencyKey = idempotencyKey,
            PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
            Attempts = 0,
        });
    }
}
