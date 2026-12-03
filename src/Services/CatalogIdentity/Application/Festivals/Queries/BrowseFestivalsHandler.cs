using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Festivals;

namespace EventBooking.CatalogIdentity.Application.Festivals.Queries;

public sealed class BrowseFestivalsHandler(IFestivalRepository festivalRepository)
{
    public async Task<PagedResult<FestivalSummaryDto>> HandleAsync(BrowseFestivalsQuery query, CancellationToken cancellationToken)
    {
        var page = await festivalRepository.ListPublishedAsync(query.Page, query.PageSize, cancellationToken);
        var items = page.Items.Select(ToSummary).ToList();
        return new PagedResult<FestivalSummaryDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    private static FestivalSummaryDto ToSummary(Festival festival)
    {
        var priceRange = festival.GetPriceRange();
        var schedule = festival.GetSchedule();
        return new FestivalSummaryDto(
            festival.Id, festival.Title, festival.Status.ToString(), schedule.Start, schedule.End,
            priceRange?.Min.Amount, priceRange?.Max.Amount, priceRange?.Min.Currency, festival.Items.Count);
    }
}
