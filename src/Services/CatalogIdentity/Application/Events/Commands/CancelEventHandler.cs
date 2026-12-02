using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Events.Commands;

public sealed class CancelEventHandler(
    IEventRepository eventRepository,
    INotificationOutboxWriter outboxWriter,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task HandleAsync(CancelEventCommand command, CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetForOwnerAsync(command.EventId, command.CallerUserId, cancellationToken);
        var now = clock.UtcNow;
        @event.Cancel(command.Reason, now);

        var payload = new EventCancelledPayload(@event.Id, @event.Title, command.Reason, now);
        outboxWriter.Enqueue(
            NotificationMessageTypes.EventCancelled,
            version: 1,
            payload,
            command.CorrelationId,
            idempotencyKey: $"event-cancelled:{@event.Id}:{@event.Version}");

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
