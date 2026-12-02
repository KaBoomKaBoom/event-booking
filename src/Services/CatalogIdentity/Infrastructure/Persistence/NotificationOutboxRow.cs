namespace EventBooking.CatalogIdentity.Infrastructure.Persistence;

/// <summary>
/// Persistence-only shape for the notification outbox (never exposed through HTTP or used as a
/// messaging contract directly; the publisher deserializes <see cref="PayloadJson"/> back into the
/// matching <c>NotificationMessageEnvelope&lt;TPayload&gt;</c> before publishing).
/// </summary>
public sealed class NotificationOutboxRow
{
    public Guid Id { get; set; }
    public string MessageType { get; set; } = null!;
    public int Version { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Producer { get; set; } = null!;
    public Guid CorrelationId { get; set; }
    public string IdempotencyKey { get; set; } = null!;
    public string PayloadJson { get; set; } = null!;
    public DateTimeOffset? PublishedAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}
