namespace EventBooking.CatalogIdentity.Application.Abstractions;

/// <summary>
/// Stages a notification message against the current EF Core change tracker; it is not sent until the
/// same <see cref="IUnitOfWork.SaveChangesAsync"/> call that persists the triggering aggregate change
/// commits (outbox reliability pattern, CLAUDE.md "notification outbox reliability").
/// </summary>
public interface INotificationOutboxWriter
{
    void Enqueue<TPayload>(string messageType, int version, TPayload payload, Guid correlationId, string idempotencyKey)
        where TPayload : notnull;
}
