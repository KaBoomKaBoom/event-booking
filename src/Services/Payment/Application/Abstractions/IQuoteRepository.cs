using EventBooking.Payment.Domain.Pricing;

namespace EventBooking.Payment.Application.Abstractions;

public interface IQuoteRepository
{
    Task<Quote?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(Quote quote, CancellationToken cancellationToken = default);
}
