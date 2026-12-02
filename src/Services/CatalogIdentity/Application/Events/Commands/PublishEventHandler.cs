using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Events.Commands;

public sealed class PublishEventHandler(IEventRepository eventRepository, IUnitOfWork unitOfWork, IClock clock)
{
    public async Task HandleAsync(PublishEventCommand command, CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetForOwnerAsync(command.EventId, command.CallerUserId, cancellationToken);
        @event.Publish(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
