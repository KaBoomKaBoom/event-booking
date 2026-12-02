using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Events.Queries;

/// <summary>FR-12: event detail. Draft/Cancelled events are visible only to their owner or an Administrator.</summary>
public sealed record GetEventDetailQuery(Guid EventId, Guid? CallerUserId, UserRole? CallerRole);

public sealed record TicketTypeDto(Guid TicketTypeId, string Name, decimal Price, string Currency, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd);

public sealed record EventDetailDto(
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
    IReadOnlyCollection<TicketTypeDto> TicketTypes);
