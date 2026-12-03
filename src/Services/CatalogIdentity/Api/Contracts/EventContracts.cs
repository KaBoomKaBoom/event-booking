namespace EventBooking.CatalogIdentity.Api.Contracts;

public sealed record TicketTypeRequest(string Name, decimal Price, string Currency, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd);

public sealed record CreateEventRequest(
    string Title,
    string Description,
    string Venue,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Category,
    string City,
    string AdmissionMode,
    List<TicketTypeRequest> TicketTypes);

public sealed record UpdateEventRequest(
    string Title,
    string Description,
    string Venue,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Category,
    string City);

public sealed record CancelEventRequest(string Reason);

public sealed record CloneEventRequest(DateTimeOffset NewStartsAt, DateTimeOffset NewEndsAt);

public sealed record EventIdResponse(Guid EventId);

public sealed record TicketTypeResponse(Guid TicketTypeId, string Name, decimal Price, string Currency, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd);

public sealed record EventSummaryResponse(
    Guid EventId,
    string Title,
    string Venue,
    string City,
    string Category,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? Currency);

public sealed record MyEventSummaryResponse(
    Guid EventId,
    string Title,
    string Status,
    string Venue,
    string City,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public sealed record EventDetailResponse(
    Guid EventId,
    Guid OwnerId,
    string Status,
    string Title,
    string Description,
    string Venue,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Category,
    string City,
    string AdmissionMode,
    IReadOnlyCollection<TicketTypeResponse> TicketTypes);
