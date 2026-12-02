namespace EventBooking.CatalogIdentity.Application.Events.Commands;

/// <summary>FR-09: duplicate an existing event as a new Draft (Prototype pattern) with a fresh schedule.</summary>
public sealed record CloneEventCommand(Guid SourceEventId, Guid CallerUserId, DateTimeOffset NewStartsAt, DateTimeOffset NewEndsAt);

public sealed record CloneEventResult(Guid EventId);
