namespace EventBooking.CatalogIdentity.Api.Contracts;

public sealed record CreateFestivalRequest(string Title);

public sealed record FestivalIdResponse(Guid FestivalId);

public sealed record AddEventToFestivalRequest(Guid EventId);

public sealed record FestivalSummaryResponse(
    Guid FestivalId, string Title, string Status, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    decimal? MinPrice, decimal? MaxPrice, string? Currency, int EventCount);

public sealed record FestivalEventSummaryResponse(
    Guid EventId, string Title, string Venue, string City, string Status,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, decimal? MinPrice, decimal? MaxPrice, string? Currency);

public sealed record FestivalDetailResponse(
    Guid FestivalId, Guid OwnerId, string Title, string Status, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    decimal? MinPrice, decimal? MaxPrice, string? Currency, IReadOnlyCollection<FestivalEventSummaryResponse> Events);
