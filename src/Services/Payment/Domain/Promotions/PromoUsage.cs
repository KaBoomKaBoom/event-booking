namespace EventBooking.Payment.Domain.Promotions;

/// <summary>Unique (PromoCodeId, BookingId) claim record; released on failed payment, retained on success.</summary>
public sealed class PromoUsage
{
    public Guid Id { get; private init; }
    public Guid PromoCodeId { get; private init; }
    public Guid BookingId { get; private init; }
    public bool Released { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }

    private PromoUsage() { }

    public static PromoUsage Create(Guid promoCodeId, Guid bookingId, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        PromoCodeId = promoCodeId,
        BookingId = bookingId,
        CreatedAt = now,
    };

    public void Release() => Released = true;
}
