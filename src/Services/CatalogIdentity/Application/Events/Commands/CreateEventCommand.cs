using EventBooking.CatalogIdentity.Application.Events.Dtos;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Application.Events.Commands;

/// <summary>FR-06/FR-07: an approved Organizer drafts a new event with its ticket types.</summary>
public sealed record CreateEventCommand(
    Guid OwnerId,
    string Title,
    string Description,
    string Venue,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Category,
    string City,
    AdmissionMode AdmissionMode,
    IReadOnlyCollection<TicketTypeInput> TicketTypes);

public sealed record CreateEventResult(Guid EventId);
