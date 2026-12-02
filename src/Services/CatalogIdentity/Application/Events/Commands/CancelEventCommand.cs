namespace EventBooking.CatalogIdentity.Application.Events.Commands;

/// <summary>FR-06: cancellation also notifies Notification & Reporting (EventCancelled, FR-23 downstream).</summary>
public sealed record CancelEventCommand(Guid EventId, Guid CallerUserId, string Reason, Guid CorrelationId);
