using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Application.Events.Queries;

public sealed class MyEventsHandler(IEventRepository eventRepository)
{
    public async Task<PagedResult<MyEventSummaryDto>> HandleAsync(MyEventsQuery query, CancellationToken cancellationToken)
    {
        var page = await eventRepository.GetByOwnerAsync(query.OwnerId, query.Page, query.PageSize, cancellationToken);
        var items = page.Items.Select(ToSummary).ToList();
        return new PagedResult<MyEventSummaryDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    private static MyEventSummaryDto ToSummary(Event @event) => new(
        @event.Id, @event.Title, @event.Status.ToString(), @event.Venue, @event.City, @event.StartsAt, @event.EndsAt);
}
