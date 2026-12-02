using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Events.Dtos;

namespace EventBooking.CatalogIdentity.Application.Events.Queries;

/// <summary>FR-11: public browse/search/filter of Published events only.</summary>
public sealed record BrowseEventsQuery(EventSearchCriteria Criteria);

public sealed record EventSummaryDto(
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
