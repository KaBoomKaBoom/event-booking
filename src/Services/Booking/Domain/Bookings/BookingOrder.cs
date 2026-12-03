using EventBooking.Booking.Domain.Common;

namespace EventBooking.Booking.Domain.Bookings;

/// <summary>
/// The booking aggregate root (named <c>BookingOrder</c>, not <c>Booking</c>, to avoid colliding with
/// the <c>EventBooking.Booking</c> root namespace — the same issue and fix as Payment's
/// <c>PaymentTransaction</c>). Every transition goes through the State pattern registry in
/// <see cref="BookingStateRegistry"/>; this class never inspects <see cref="Status"/> to decide
/// legality itself.
/// </summary>
public sealed class BookingOrder
{
    private readonly List<BookingItem> _items = [];
    private readonly List<Ticket> _tickets = [];

    public Guid Id { get; private init; }
    public Guid UserId { get; private init; }
    public Guid EventId { get; private init; }
    public BookingStatus Status { get; private set; }
    public BookingPaymentStatus PaymentStatus { get; private set; }
    public Guid? QuoteId { get; private set; }
    public Guid? PaymentId { get; private set; }
    public Money? Total { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public int Version { get; private set; }

    /// <summary>
    /// The code validated by the reservation Chain of Responsibility's PromoCodeHandler, carried
    /// forward so ConfirmPaymentAsync's quote step actually applies it (previously discarded after
    /// reservation - the quote was always built with promoCode: null, so a validated code never
    /// affected the charged price).
    /// </summary>
    public string? PromoCode { get; private init; }

    public IReadOnlyList<BookingItem> Items => _items;
    public IReadOnlyList<Ticket> Tickets => _tickets;

    private BookingOrder() { }

    public static BookingOrder CreateReserved(Guid userId, Guid eventId, IReadOnlyCollection<BookingItem> items, DateTimeOffset now, TimeSpan holdDuration, string? promoCode = null)
    {
        if (items.Count == 0)
        {
            throw new DomainValidationException("A booking requires at least one item.");
        }

        var booking = new BookingOrder
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EventId = eventId,
            Status = BookingStatus.Reserved,
            PaymentStatus = BookingPaymentStatus.Pending,
            CreatedAt = now,
            ExpiresAt = now.Add(holdDuration),
            PromoCode = promoCode,
        };

        foreach (var item in items)
        {
            item.AssignBookingId(booking.Id);
        }

        booking._items.AddRange(items);
        return booking;
    }

    private void TransitionTo(BookingStatus target)
    {
        var current = BookingStateRegistry.For(Status);
        if (!current.CanTransitionTo(target))
        {
            throw new InvalidStateTransitionException($"Cannot transition booking from '{Status}' to '{target}'.");
        }

        Status = target;
        Version++;
    }

    public bool IsExpired(DateTimeOffset now) => Status == BookingStatus.Reserved && now > ExpiresAt;

    public void AttachQuote(Guid quoteId, Money total)
    {
        QuoteId = quoteId;
        Total = total;
    }

    public void MarkPaid(Guid paymentId)
    {
        TransitionTo(BookingStatus.Paid);
        PaymentStatus = BookingPaymentStatus.Completed;
        PaymentId = paymentId;
    }

    public void MarkPaymentFailed()
    {
        PaymentStatus = BookingPaymentStatus.Failed;
        TransitionTo(BookingStatus.Cancelled);
    }

    public void IssueTickets(Func<Guid, string> qrCodeFactory, DateTimeOffset now)
    {
        TransitionTo(BookingStatus.Issued);
        foreach (var item in _items)
        {
            for (var i = 0; i < item.Quantity; i++)
            {
                _tickets.Add(Ticket.Issue(Id, item.TicketTypeId, qrCodeFactory(item.TicketTypeId), now));
            }
        }
    }

    public void MarkExpired() => TransitionTo(BookingStatus.Expired);

    public void Cancel()
    {
        TransitionTo(BookingStatus.Cancelled);
        foreach (var ticket in _tickets)
        {
            ticket.Cancel();
        }
    }

    public void MarkRefunded()
    {
        TransitionTo(BookingStatus.Refunded);
        PaymentStatus = BookingPaymentStatus.Refunded;
    }

    public Ticket ScanTicket(string qrCode, DateTimeOffset now)
    {
        var ticket = _tickets.FirstOrDefault(t => t.QrCode == qrCode)
            ?? throw new DomainValidationException("Ticket not found on this booking.");

        ticket.Scan(now);
        if (_tickets.All(t => t.Status != TicketStatus.Issued))
        {
            TransitionTo(BookingStatus.Used);
        }

        return ticket;
    }
}
