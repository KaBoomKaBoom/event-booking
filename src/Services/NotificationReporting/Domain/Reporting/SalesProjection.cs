namespace EventBooking.NotificationReporting.Domain.Reporting;

/// <summary>
/// Tickets-sold count per (event, ticket type), maintained incrementally by the Observer's reporting
/// subscriber from consumed <c>TicketIssued</c> (increment) and <c>BookingCancelled</c>/<c>RefundCompleted</c>
/// (decrement) messages. Ticket-type name and unit price are resolved from Catalog at report-build time
/// (see <c>GetSalesReportHandler</c>) rather than stored here, since they belong to Catalog, not Booking.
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

    /// <summary>A cancelled/refunded booking's tickets are no longer "sold" (docs/full-functional-test.md
    /// minor issue #1: a refunded ticket was still counted as sold). Clamped at zero: duplicate delivery
    /// of the same message must be harmless, not drive the count negative.</summary>
    public void ApplyRefundOrCancellation(int quantity, DateTimeOffset now)
    {
        TicketsSold = Math.Max(0, TicketsSold - quantity);
        LastUpdatedAt = now;
    }
}
