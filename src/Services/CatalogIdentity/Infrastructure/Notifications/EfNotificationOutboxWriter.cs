using System.Text.Json;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;

namespace EventBooking.CatalogIdentity.Infrastructure.Notifications;

/// <summary>
/// Stages a row on the current <see cref="CatalogDbContext"/> change tracker; nothing is sent to
/// RabbitMQ until the surrounding command's <c>SaveChangesAsync</c> commits it alongside the aggregate
/// change it describes (outbox reliability pattern).
/// </summary>
public sealed class EfNotificationOutboxWriter(CatalogDbContext dbContext) : INotificationOutboxWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Enqueue<TPayload>(string messageType, int version, TPayload payload, Guid correlationId, string idempotencyKey)
        where TPayload : notnull
    {
        dbContext.NotificationOutbox.Add(new NotificationOutboxRow
        {
            Id = Guid.NewGuid(),
            MessageType = messageType,
            Version = version,
            OccurredAt = DateTimeOffset.UtcNow,
            Producer = BuildingBlocks.Contracts.NotificationProducers.Catalog,
            CorrelationId = correlationId,
            IdempotencyKey = idempotencyKey,
            PayloadJson = JsonSerializer.Serialize(payload, JsonOptions),
            Attempts = 0,
        });
    }
}
