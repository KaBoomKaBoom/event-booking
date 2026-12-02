namespace EventBooking.Booking.Domain.Bookings.Validation;

/// <summary>
/// Chain of Responsibility (17-design-patterns.md #10): each handler returns a precise failure or
/// delegates to the next. Order is fixed per 08-booking-service.md: PublishedEvent, Availability,
/// UserStatus, PerUserLimit, PromoCode.
/// </summary>
public abstract class ReservationValidationHandler
{
    private ReservationValidationHandler? _next;

    public ReservationValidationHandler SetNext(ReservationValidationHandler next)
    {
        _next = next;
        return next;
    }

    public ReservationValidationFailure? Handle(ReservationContext context)
    {
        var failure = Check(context);
        return failure ?? _next?.Handle(context);
    }

    protected abstract ReservationValidationFailure? Check(ReservationContext context);
}

public sealed class PublishedEventHandler : ReservationValidationHandler
{
    protected override ReservationValidationFailure? Check(ReservationContext context) =>
        context.EventIsPublished ? null : new ReservationValidationFailure("event_not_published", "The event is not currently published.");
}

public sealed class AvailabilityHandler : ReservationValidationHandler
{
    protected override ReservationValidationFailure? Check(ReservationContext context)
    {
        foreach (var (ticketTypeId, requested) in context.RequestedQuantityByTicketType)
        {
            var available = context.AvailableQuantityByTicketType.GetValueOrDefault(ticketTypeId, 0);
            if (available < requested)
            {
                return new ReservationValidationFailure("insufficient_availability", $"Only {available} unit(s) remain for ticket type '{ticketTypeId}'.");
            }
        }

        return null;
    }
}

public sealed class UserStatusHandler : ReservationValidationHandler
{
    protected override ReservationValidationFailure? Check(ReservationContext context) =>
        context.UserIsActive ? null : new ReservationValidationFailure("user_inactive", "The account is not active.");
}

public sealed class PerUserLimitHandler : ReservationValidationHandler
{
    protected override ReservationValidationFailure? Check(ReservationContext context) =>
        context.ExistingUserTicketCountForEvent + context.RequestedQuantityTotal > context.MaxTicketsPerUser
            ? new ReservationValidationFailure("per_user_limit_exceeded", $"Maximum {context.MaxTicketsPerUser} tickets per user per event.")
            : null;
}

/// <summary>
/// Shape-only check: Booking does not own promo codes, so it cannot confirm validity here. Authoritative
/// validity is enforced by Payment during the quote step (09-payment-service.md); this handler only
/// rejects an obviously malformed code early, before any REST call is made.
/// </summary>
public sealed class PromoCodeHandler : ReservationValidationHandler
{
    protected override ReservationValidationFailure? Check(ReservationContext context) =>
        context.PromoCode is not null && (context.PromoCode.Length == 0 || context.PromoCode.Length > 64)
            ? new ReservationValidationFailure("promo_code_malformed", "Promo code has an invalid length.")
            : null;
}
