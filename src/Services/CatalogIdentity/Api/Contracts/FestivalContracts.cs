namespace EventBooking.CatalogIdentity.Api.Contracts;

public sealed record CreateFestivalRequest(string Title);

public sealed record FestivalIdResponse(Guid FestivalId);

public sealed record AddEventToFestivalRequest(Guid EventId);
