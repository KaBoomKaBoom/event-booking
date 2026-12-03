using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Festivals.Queries;

public sealed class GetFestivalDetailHandler(IFestivalRepository festivalRepository)
{
    public async Task<FestivalDetailDto> HandleAsync(GetFestivalDetailQuery query, CancellationToken cancellationToken)
    {
        var festival = await festivalRepository.GetByIdAsync(query.FestivalId, cancellationToken)
            ?? throw new NotFoundException("Festival not found.");

        var isOwnerOrAdmin = query.CallerUserId == festival.OwnerId || query.CallerRole == UserRole.Administrator;
        if (festival.Status != EventStatus.Published && !isOwnerOrAdmin)
        {
            throw new NotFoundException("Festival not found.");
        }

        var priceRange = festival.GetPriceRange();
        var schedule = festival.GetSchedule();
        var events = festival.Items.OfType<SingleEvent>().Select(ToEventSummary).ToList();

        return new FestivalDetailDto(
            festival.Id, festival.OwnerId, festival.Title, festival.Status.ToString(),
            schedule.Start, schedule.End,
            priceRange?.Min.Amount, priceRange?.Max.Amount, priceRange?.Min.Currency,
            events);
    }

    private static FestivalEventSummaryDto ToEventSummary(SingleEvent component)
    {
        var @event = component.Event;
        var prices = @event.TicketTypes.Select(t => t.Price).ToList();
        return new FestivalEventSummaryDto(
            @event.Id, @event.Title, @event.Venue, @event.City, @event.Status.ToString(),
            @event.StartsAt, @event.EndsAt,
            prices.Count == 0 ? null : prices.Min(p => p.Amount),
            prices.Count == 0 ? null : prices.Max(p => p.Amount),
            prices.Count == 0 ? null : prices[0].Currency);
    }
}
