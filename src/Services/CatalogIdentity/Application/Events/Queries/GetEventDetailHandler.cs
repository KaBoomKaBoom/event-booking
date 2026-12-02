using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Events.Queries;

/// <summary>
/// Availability is not included here: it is Booking's authoritative inventory and is not yet exposed
/// over internal REST (CLAUDE.md "Business ownership" — Booking owns inventory, Catalog never decides
/// reservation outcomes). Deferred until Booking's reservation slice exists; see component doc.
/// </summary>
public sealed class GetEventDetailHandler(IEventRepository eventRepository)
{
    public async Task<EventDetailDto> HandleAsync(GetEventDetailQuery query, CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetByIdAsync(query.EventId, cancellationToken)
            ?? throw new NotFoundException("Event not found.");

        var isOwnerOrAdmin = query.CallerUserId == @event.OwnerId || query.CallerRole == UserRole.Administrator;
        if (@event.Status != EventStatus.Published && !isOwnerOrAdmin)
        {
            throw new NotFoundException("Event not found.");
        }

        return new EventDetailDto(
            @event.Id,
            @event.OwnerId,
            @event.Status.ToString(),
            @event.Title,
            @event.Description,
            @event.Venue,
            @event.StartsAt,
            @event.EndsAt,
            @event.Category,
            @event.City,
            @event.AdmissionMode.ToString(),
            @event.TicketTypes
                .Select(t => new TicketTypeDto(t.Id, t.Name, t.Price.Amount, t.Price.Currency, t.Quantity, t.SalesStart, t.SalesEnd))
                .ToList());
    }
}
