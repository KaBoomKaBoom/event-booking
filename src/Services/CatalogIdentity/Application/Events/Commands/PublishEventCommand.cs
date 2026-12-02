namespace EventBooking.CatalogIdentity.Application.Events.Commands;

public sealed record PublishEventCommand(Guid EventId, Guid CallerUserId);
