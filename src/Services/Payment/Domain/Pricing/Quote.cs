using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Pricing;

/// <summary>
/// A priced-and-breakdown snapshot for one booking attempt (09-payment-service.md "Boundary and
/// contracts"). Built by the Application layer's Decorator price-calculator chain; the entity itself
/// only stores the already-computed result.
/// </summary>
public sealed class Quote
{
    private readonly List<QuoteLine> _lines = [];
    private readonly List<PriceBreakdownLine> _breakdown = [];

    public Guid Id { get; private init; }
    public Guid BookingId { get; private init; }
    public Guid UserId { get; private init; }
    public Guid EventId { get; private init; }
    public string Currency { get; private init; } = null!;
    public Guid? PromoCodeId { get; private init; }
    public Money Total { get; private init; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset ExpiresAt { get; private init; }

    public IReadOnlyList<QuoteLine> Lines => _lines;
    public IReadOnlyList<PriceBreakdownLine> Breakdown => _breakdown;

    private Quote() { }

    public static Quote Create(
        Guid bookingId, Guid userId, Guid eventId, string currency, Guid? promoCodeId,
        IReadOnlyCollection<QuoteLine> lines, IReadOnlyCollection<PriceBreakdownLine> breakdown, Money total,
        DateTimeOffset now, TimeSpan lifetime)
    {
        if (lines.Count == 0)
        {
            throw new DomainValidationException("A quote must have at least one line.");
        }

        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            UserId = userId,
            EventId = eventId,
            Currency = currency,
            PromoCodeId = promoCodeId,
            Total = total,
            CreatedAt = now,
            ExpiresAt = now.Add(lifetime),
        };

        quote._lines.AddRange(lines);
        quote._breakdown.AddRange(breakdown);
        return quote;
    }

    public bool IsExpired(DateTimeOffset now) => now > ExpiresAt;

    /// <summary>Reconstructs a Quote already in storage. Never used to create a new quote — that always goes through <see cref="Create"/>.</summary>
    public static Quote Rehydrate(
        Guid id, Guid bookingId, Guid userId, Guid eventId, string currency, Guid? promoCodeId,
        IReadOnlyCollection<QuoteLine> lines, IReadOnlyCollection<PriceBreakdownLine> breakdown, Money total,
        DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        var quote = new Quote
        {
            Id = id,
            BookingId = bookingId,
            UserId = userId,
            EventId = eventId,
            Currency = currency,
            PromoCodeId = promoCodeId,
            Total = total,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
        };

        quote._lines.AddRange(lines);
        quote._breakdown.AddRange(breakdown);
        return quote;
    }
}
