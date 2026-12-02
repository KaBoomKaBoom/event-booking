namespace EventBooking.CatalogIdentity.Application.Festivals.Commands;

/// <summary>FR-10: an approved Organizer starts a new, empty festival grouping.</summary>
public sealed record CreateFestivalCommand(Guid OwnerId, string Title);

public sealed record CreateFestivalResult(Guid FestivalId);
