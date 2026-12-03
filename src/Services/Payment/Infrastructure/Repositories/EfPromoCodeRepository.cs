using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Domain.Promotions;
using EventBooking.Payment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Payment.Infrastructure.Repositories;

public sealed class EfPromoCodeRepository(PaymentDbContext dbContext) : IPromoCodeRepository
{
    public Task<PromoCode?> GetByNormalizedCodeAsync(string normalizedCode, CancellationToken cancellationToken = default) =>
        dbContext.PromoCodes.FirstOrDefaultAsync(p => p.NormalizedCode == normalizedCode, cancellationToken);

    public Task<PromoCode?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.PromoCodes.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<List<PromoCode>> GetByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        dbContext.PromoCodes.Where(p => p.EventId == eventId).ToListAsync(cancellationToken);

    public async Task AddAsync(PromoCode promoCode, CancellationToken cancellationToken = default) =>
        await dbContext.PromoCodes.AddAsync(promoCode, cancellationToken);
}

public sealed class EfPromoUsageRepository(PaymentDbContext dbContext) : IPromoUsageRepository
{
    public Task<PromoUsage?> GetByPromoAndBookingAsync(Guid promoCodeId, Guid bookingId, CancellationToken cancellationToken = default) =>
        dbContext.PromoUsages.FirstOrDefaultAsync(u => u.PromoCodeId == promoCodeId && u.BookingId == bookingId, cancellationToken);

    public async Task AddAsync(PromoUsage usage, CancellationToken cancellationToken = default) =>
        await dbContext.PromoUsages.AddAsync(usage, cancellationToken);
}
