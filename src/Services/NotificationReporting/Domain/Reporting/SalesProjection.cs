namespace EventBooking.NotificationReporting.Domain.Reporting;

/// <summary>
/// Tickets-sold count per (event, ticket type), maintained incrementally by the Observer's reporting
/// subscriber from consumed <c>TicketIssued</c> messages. Revenue amounts are deliberately not tracked
/// here: <c>TicketIssuedPayload</c> carries no price, and 10-notification-reporting-service.md itself
/// flags "the definition of revenue is an open decision" — a documented gap, not a silent omission.
/// </summary>
public sealed class SalesProjection
{
    public Guid EventId { get; private init; }
    public Guid TicketTypeId { get; private init; }
    public int TicketsSold { get; private set; }
    public DateTimeOffset LastUpdatedAt { get; private set; }

    private SalesProjection() { }

    public static SalesProjection CreateEmpty(Guid eventId, Guid ticketTypeId, DateTimeOffset now) => new()
    {
        EventId = eventId,
        TicketTypeId = ticketTypeId,
        LastUpdatedAt = now,
    };

    public void ApplyTicketIssued(DateTimeOffset now)
    {
        TicketsSold++;
        LastUpdatedAt = now;
    }
}
