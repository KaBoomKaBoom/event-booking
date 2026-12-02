using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Application.Events.Queries;

public sealed class BrowseEventsHandler(IEventRepository eventRepository)
{
    public async Task<PagedResult<EventSummaryDto>> HandleAsync(BrowseEventsQuery query, CancellationToken cancellationToken)
    {
        var page = await eventRepository.SearchPublishedAsync(query.Criteria, cancellationToken);
        var items = page.Items.Select(ToSummary).ToList();
        return new PagedResult<EventSummaryDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    private static EventSummaryDto ToSummary(Event @event)
    {
        var prices = @event.TicketTypes.Select(t => t.Price).ToList();
        return new EventSummaryDto(
            @event.Id,
            @event.Title,
            @event.Venue,
            @event.City,
            @event.Category,
            @event.StartsAt,
            @event.EndsAt,
            prices.Count == 0 ? null : prices.Min(p => p.Amount),
            prices.Count == 0 ? null : prices.Max(p => p.Amount),
            prices.Count == 0 ? null : prices[0].Currency);
    }
}
