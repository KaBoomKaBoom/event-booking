namespace EventBooking.NotificationReporting.Application.Abstractions;

/// <summary>CLAUDE.md "persists a processed-message/deduplication record... acknowledges only after the local delivery/projection effect commits".</summary>
public interface IProcessedMessageStore
{
    Task<bool> IsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default);

    Task MarkProcessedAsync(Guid messageId, string messageType, CancellationToken cancellationToken = default);
}
