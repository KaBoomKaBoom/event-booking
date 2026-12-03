using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Festivals.Queries;

/// <summary>FR-10: festival detail. A Draft/Cancelled festival (no Published child) is visible only to its owner or an Administrator.</summary>
public sealed record GetFestivalDetailQuery(Guid FestivalId, Guid? CallerUserId, UserRole? CallerRole);

public sealed record FestivalEventSummaryDto(
    Guid EventId, string Title, string Venue, string City, string Status,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, decimal? MinPrice, decimal? MaxPrice, string? Currency);

public sealed record FestivalDetailDto(
    Guid FestivalId,
    Guid OwnerId,
    string Title,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    decimal? MinPrice,
    decimal? MaxPrice,
    string? Currency,
    IReadOnlyCollection<FestivalEventSummaryDto> Events);
