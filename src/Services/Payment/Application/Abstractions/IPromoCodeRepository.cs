using EventBooking.Payment.Domain.Promotions;

namespace EventBooking.Payment.Application.Abstractions;

public interface IPromoCodeRepository
{
    Task<PromoCode?> GetByNormalizedCodeAsync(string normalizedCode, CancellationToken cancellationToken = default);

    Task<PromoCode?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(PromoCode promoCode, CancellationToken cancellationToken = default);
}

public interface IPromoUsageRepository
{
    Task<PromoUsage?> GetByPromoAndBookingAsync(Guid promoCodeId, Guid bookingId, CancellationToken cancellationToken = default);

    Task AddAsync(PromoUsage usage, CancellationToken cancellationToken = default);
}
