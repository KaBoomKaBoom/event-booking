namespace EventBooking.CatalogIdentity.Application.Events.Dtos;

/// <summary>FR-11: browse/search/filter parameters for the public Published-events catalog.</summary>
public sealed record EventSearchCriteria(
    string? SearchText,
    string? Category,
    string? City,
    int Page,
    int PageSize)
{
    public int Skip => Math.Max(0, Page - 1) * PageSize;
}
