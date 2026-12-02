using EventBooking.Booking.Domain.Common;

namespace EventBooking.Booking.Domain.Bookings;

/// <summary>A unique, scan-once ticket (CLAUDE.md "A QR code is unique and a ticket scan succeeds only once").</summary>
public sealed class Ticket
{
    public Guid Id { get; private init; }
    public Guid BookingId { get; private init; }
    public Guid TicketTypeId { get; private init; }
    public string QrCode { get; private init; } = null!;
    public TicketStatus Status { get; private set; }
    public DateTimeOffset IssuedAt { get; private init; }
    public DateTimeOffset? ScannedAt { get; private set; }

    private Ticket() { }

    public static Ticket Issue(Guid bookingId, Guid ticketTypeId, string qrCode, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(qrCode))
        {
            throw new DomainValidationException("A ticket requires a unique QR code.");
        }

        return new Ticket
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            TicketTypeId = ticketTypeId,
            QrCode = qrCode,
            Status = TicketStatus.Issued,
            IssuedAt = now,
        };
    }

    /// <summary>Succeeds only once: a second scan of the same ticket is rejected, not silently re-accepted.</summary>
    public void Scan(DateTimeOffset now)
    {
        if (Status != TicketStatus.Issued)
        {
            throw new InvalidStateTransitionException($"Ticket is '{Status}'; only an Issued ticket can be scanned.");
        }

        Status = TicketStatus.Used;
        ScannedAt = now;
    }

    public void Cancel() => Status = TicketStatus.Cancelled;
}
