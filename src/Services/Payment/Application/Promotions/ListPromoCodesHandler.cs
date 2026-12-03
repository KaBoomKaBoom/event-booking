using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Promotions;

namespace EventBooking.Payment.Application.Promotions;

/// <summary>Backs <c>GET /api/promo-codes?eventId=</c>, scoped to the caller's own event (or any event for an Administrator).</summary>
public sealed class ListPromoCodesHandler(IPromoCodeRepository promoCodeRepository, ICatalogEventClient catalogEventClient)
{
    public async Task<List<PromoCodeSummary>> HandleAsync(ListPromoCodesQuery query, CancellationToken cancellationToken)
    {
        var @event = await catalogEventClient.GetEventAsync(query.EventId, cancellationToken)
            ?? throw new ResourceNotFoundException("Event not found.");

        if (query.CallerRole != "Administrator" && @event.OwnerId != query.CallerId)
        {
            throw new ForbiddenException("You do not own this event.");
        }

        var promoCodes = await promoCodeRepository.GetByEventIdAsync(query.EventId, cancellationToken);
        return promoCodes.Select(ToSummary).ToList();
    }

    private static PromoCodeSummary ToSummary(PromoCode promoCode) => new(
        promoCode.Id,
        promoCode.NormalizedCode,
        promoCode.DiscountType.ToString(),
        promoCode.PercentageValue,
        promoCode.FixedAmountValue?.Amount,
        promoCode.FixedAmountValue?.Currency,
        promoCode.EventId,
        promoCode.StartsAt,
        promoCode.EndsAt,
        promoCode.Active,
        promoCode.MaxUses,
        promoCode.ConsumedUses);
}
