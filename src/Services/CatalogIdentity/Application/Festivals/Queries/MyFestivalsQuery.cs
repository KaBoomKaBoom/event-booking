namespace EventBooking.CatalogIdentity.Application.Festivals.Queries;

/// <summary>FR-10: an organizer's own festival dashboard list, all statuses, owner-scoped.</summary>
public sealed record MyFestivalsQuery(Guid OwnerId, int Page, int PageSize);
