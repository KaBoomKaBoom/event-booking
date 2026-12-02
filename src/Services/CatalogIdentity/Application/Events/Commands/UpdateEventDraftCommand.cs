namespace EventBooking.CatalogIdentity.Application.Events.Commands;

/// <summary>FR-06: edits permitted only while the event is still Draft.</summary>
public sealed record UpdateEventDraftCommand(
    Guid EventId,
    Guid CallerUserId,
    string Title,
    string Description,
    string Venue,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Category,
    string City);
