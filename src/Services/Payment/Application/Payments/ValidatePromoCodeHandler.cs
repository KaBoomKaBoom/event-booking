using EventBooking.Payment.Application.Abstractions;

namespace EventBooking.Payment.Application.Payments;

public sealed record ValidatePromoCodeCommand(string Code, Guid EventId);

/// <summary>
/// Checked by Booking at reservation time (docs/full-functional-test.md #3 fix), reusing the same
/// lookup+validity check <see cref="GetQuoteHandler"/> applies at quote time, so a nonexistent or
/// exhausted code is rejected before a Reserved booking is ever created instead of only once payment
/// is attempted.
/// </summary>
public sealed class ValidatePromoCodeHandler(IPromoCodeRepository promoCodeRepository, IClock clock)
{
    public async Task<bool> HandleAsync(ValidatePromoCodeCommand command, CancellationToken cancellationToken = default)
    {
        var promoCode = await promoCodeRepository.GetByNormalizedCodeAsync(command.Code.Trim().ToUpperInvariant(), cancellationToken);
        return promoCode is not null && promoCode.IsValidFor(command.EventId, clock.UtcNow);
    }
}
