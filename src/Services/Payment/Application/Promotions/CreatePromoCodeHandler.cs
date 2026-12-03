using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Common;
using EventBooking.Payment.Domain.Promotions;

namespace EventBooking.Payment.Application.Promotions;

/// <summary>
/// Backs <c>POST /api/promo-codes</c> (09-payment-service.md: "Organizers use POST/GET /api/promo-codes
/// within their event ownership scope"). Payment owns promo codes but not event ownership, so ownership
/// is verified through a protected internal REST call to Catalog rather than a shared database
/// (CLAUDE.md "database-per-service rule").
/// </summary>
public sealed class CreatePromoCodeHandler(
    IPromoCodeRepository promoCodeRepository,
    ICatalogEventClient catalogEventClient,
    IUnitOfWork unitOfWork)
{
    public async Task<CreatePromoCodeResult> HandleAsync(CreatePromoCodeCommand command, CancellationToken cancellationToken)
    {
        if (command.EventId is { } eventId)
        {
            var @event = await catalogEventClient.GetEventAsync(eventId, cancellationToken)
                ?? throw new ResourceNotFoundException("Event not found.");

            if (command.CallerRole != "Administrator" && @event.OwnerId != command.CallerId)
            {
                throw new ForbiddenException("You do not own this event.");
            }
        }
        else if (command.CallerRole != "Administrator")
        {
            // An Organizer only has ownership scope over their own events; a promo code with no EventId
            // applies platform-wide, which only an Administrator may create.
            throw new ForbiddenException("Only an administrator can create a promo code that is not scoped to one event.");
        }

        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        if (await promoCodeRepository.GetByNormalizedCodeAsync(normalizedCode, cancellationToken) is not null)
        {
            throw new ConflictException("A promo code with this code already exists.");
        }

        var promoCode = command.DiscountType switch
        {
            "Percentage" => PromoCode.CreatePercentage(
                command.Code,
                command.PercentageValue ?? throw new ValidationFailedException("percentageValue is required for a Percentage discount."),
                command.EventId, command.StartsAt, command.EndsAt, command.MaxUses),
            "FixedAmount" => PromoCode.CreateFixedAmount(
                command.Code,
                new Money(
                    command.FixedAmountValue ?? throw new ValidationFailedException("fixedAmountValue is required for a FixedAmount discount."),
                    command.FixedAmountCurrency ?? throw new ValidationFailedException("fixedAmountCurrency is required for a FixedAmount discount.")),
                command.EventId, command.StartsAt, command.EndsAt, command.MaxUses),
            _ => throw new ValidationFailedException("discountType must be 'Percentage' or 'FixedAmount'."),
        };

        await promoCodeRepository.AddAsync(promoCode, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreatePromoCodeResult(promoCode.Id);
    }
}
