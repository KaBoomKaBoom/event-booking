namespace EventBooking.Booking.Domain.Bookings.Validation;

/// <summary>
/// Everything the Chain of Responsibility needs, already fetched by the Application layer (internal
/// REST reads for event/user state, Booking's own inventory snapshot). Keeping the chain itself free
/// of I/O is what lets it live in Domain per CLAUDE.md's "Domain... no framework or infrastructure
/// references" rule.
/// </summary>
public sealed record ReservationContext(
    bool EventIsPublished,
    bool UserIsActive,
    int ExistingUserTicketCountForEvent,
    int RequestedQuantityTotal,
    int MaxTicketsPerUser,
    IReadOnlyDictionary<Guid, int> AvailableQuantityByTicketType,
    IReadOnlyDictionary<Guid, int> RequestedQuantityByTicketType,
    string? PromoCode,
    bool PromoCodeIsValid,
    IReadOnlyDictionary<Guid, string> TicketTypeNamesById);

public sealed record ReservationValidationFailure(string Code, string Message);
