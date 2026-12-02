namespace EventBooking.NotificationReporting.Domain.Reporting;

/// <summary>
/// Issued/scanned counts per (event, ticket type). <see cref="TicketsScanned"/> stays 0 in this slice:
/// Booking does not publish a scan notification message (not in CLAUDE.md's fixed Booking message list),
/// and computing it would need a live REST pull to Booking that is not built yet — a documented gap, not
/// a silent omission.
/// </summary>
public sealed class AttendanceProjection
{
    public Guid EventId { get; private init; }
    public Guid TicketTypeId { get; private init; }
    public int TicketsIssued { get; private set; }
    public int TicketsScanned { get; private set; }
    public DateTimeOffset LastUpdatedAt { get; private set; }

    private AttendanceProjection() { }

    public static AttendanceProjection CreateEmpty(Guid eventId, Guid ticketTypeId, DateTimeOffset now) => new()
    {
        EventId = eventId,
        TicketTypeId = ticketTypeId,
        LastUpdatedAt = now,
    };

    public void ApplyTicketIssued(DateTimeOffset now)
    {
        TicketsIssued++;
        LastUpdatedAt = now;
    }
}
