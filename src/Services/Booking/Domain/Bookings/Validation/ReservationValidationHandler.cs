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
                var name = context.TicketTypeNamesById.GetValueOrDefault(ticketTypeId, ticketTypeId.ToString());
                return new ReservationValidationFailure("insufficient_availability", $"Only {available} unit(s) remain for ticket type '{name}'.");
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
/// Shape check plus a validity check confirmed with Payment up front (docs/full-functional-test.md
/// #3 fix): Booking still does not own promo codes, but the Application layer now asks Payment to
/// validate the code against this event before a Reserved booking is ever created, so a nonexistent
/// or exhausted code is rejected here instead of producing a booking that can never be paid.
/// </summary>
public sealed class PromoCodeHandler : ReservationValidationHandler
{
    protected override ReservationValidationFailure? Check(ReservationContext context)
    {
        if (context.PromoCode is null)
        {
            return null;
        }

        if (context.PromoCode.Length == 0 || context.PromoCode.Length > 64)
        {
            return new ReservationValidationFailure("promo_code_malformed", "Promo code has an invalid length.");
        }

        return context.PromoCodeIsValid
            ? null
            : new ReservationValidationFailure("promo_code_invalid", "Promo code is invalid, expired, or not applicable to this event.");
    }
}
