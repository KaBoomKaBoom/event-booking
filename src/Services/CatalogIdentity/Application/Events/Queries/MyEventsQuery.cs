namespace EventBooking.CatalogIdentity.Application.Events.Queries;

/// <summary>FR-09: an organizer's own event dashboard list, all statuses, owner-scoped.</summary>
public sealed record MyEventsQuery(Guid OwnerId, int Page, int PageSize);

public sealed record MyEventSummaryDto(
    Guid EventId,
    string Title,
    string Status,
    string Venue,
    string City,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
