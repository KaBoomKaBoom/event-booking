using EventBooking.BuildingBlocks.Contracts;
using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>Observer subscriber: maintains the sales/attendance projections incrementally from TicketIssued,
/// BookingCancelled (decrements sales for a previously-issued booking), and TicketScanned.</summary>
public sealed class ReportingSubscriber(
    ISalesProjectionRepository salesRepository, IAttendanceProjectionRepository attendanceRepository, IClock clock) : INotificationEventSubscriber
{
    public async Task HandleTicketIssuedAsync(TicketIssuedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var sales = await salesRepository.GetOrCreateAsync(payload.EventId, payload.TicketTypeId, cancellationToken);
        sales.ApplyTicketIssued(now);

        var attendance = await attendanceRepository.GetOrCreateAsync(payload.EventId, payload.TicketTypeId, cancellationToken);
        attendance.ApplyTicketIssued(now);
    }

    public async Task HandleBookingCancelledAsync(BookingCancelledPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken)
    {
        if (!payload.RefundRequired)
        {
            // Only an Issued (already-sold) booking's cancellation should decrement sales; a bare
            // Reserved->Cancelled transition never incremented TicketsSold in the first place.
            return;
        }

        var now = clock.UtcNow;
        foreach (var item in payload.Items)
        {
            var sales = await salesRepository.GetOrCreateAsync(payload.EventId, item.TicketTypeId, cancellationToken);
            sales.ApplyRefundOrCancellation(item.Quantity, now);
        }
    }

    public async Task HandleTicketScannedAsync(TicketScannedPayload payload, Guid messageId, Guid correlationId, CancellationToken cancellationToken)
    {
        var attendance = await attendanceRepository.GetOrCreateAsync(payload.EventId, payload.TicketTypeId, cancellationToken);
        attendance.ApplyTicketScanned(clock.UtcNow);
    }
}
