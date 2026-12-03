using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Festivals.Queries;

public sealed class MyFestivalsHandler(IFestivalRepository festivalRepository)
{
    public async Task<PagedResult<FestivalSummaryDto>> HandleAsync(MyFestivalsQuery query, CancellationToken cancellationToken)
    {
        var page = await festivalRepository.ListByOwnerAsync(query.OwnerId, query.Page, query.PageSize, cancellationToken);
        var items = page.Items.Select(f =>
        {
            var priceRange = f.GetPriceRange();
            var schedule = f.GetSchedule();
            return new FestivalSummaryDto(
                f.Id, f.Title, f.Status.ToString(), schedule.Start, schedule.End,
                priceRange?.Min.Amount, priceRange?.Max.Amount, priceRange?.Min.Currency, f.Items.Count);
        }).ToList();

        return new PagedResult<FestivalSummaryDto>(items, page.Page, page.PageSize, page.TotalCount);
    }
}
