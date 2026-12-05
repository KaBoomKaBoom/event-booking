namespace EventBooking.NotificationReporting.Domain.Reporting;

/// <summary>Issued/scanned counts per (event, ticket type), driven by TicketIssued/TicketScanned.</summary>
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

    public void ApplyTicketScanned(DateTimeOffset now)
    {
        TicketsScanned++;
        LastUpdatedAt = now;
    }
}
