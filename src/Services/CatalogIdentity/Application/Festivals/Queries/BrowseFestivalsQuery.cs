namespace EventBooking.CatalogIdentity.Application.Festivals.Queries;

/// <summary>FR-10: public browse of festivals that have at least one Published child event.</summary>
public sealed record BrowseFestivalsQuery(int Page, int PageSize);

public sealed record FestivalSummaryDto(
    Guid FestivalId, string Title, string Status, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    decimal? MinPrice, decimal? MaxPrice, string? Currency, int EventCount);
