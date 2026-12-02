namespace EventBooking.CatalogIdentity.Application.Festivals.Commands;

/// <summary>FR-10: attach an event the same organizer owns to their festival (Composite pattern).</summary>
public sealed record AddEventToFestivalCommand(Guid FestivalId, Guid EventId, Guid CallerUserId);
