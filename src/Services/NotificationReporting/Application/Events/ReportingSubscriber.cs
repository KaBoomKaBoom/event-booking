using EventBooking.BuildingBlocks.Contracts;
using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Application.Events;

/// <summary>Observer subscriber: maintains the sales/attendance projections incrementally from TicketIssued; see Domain/Reporting for the documented revenue/scan-count gaps.</summary>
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
}
