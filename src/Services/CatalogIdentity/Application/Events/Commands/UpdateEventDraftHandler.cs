using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Events.Commands;

public sealed class UpdateEventDraftHandler(IEventRepository eventRepository, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(UpdateEventDraftCommand command, CancellationToken cancellationToken)
    {
        var @event = await eventRepository.GetForOwnerAsync(command.EventId, command.CallerUserId, cancellationToken);

        @event.EditDraft(
            command.Title,
            command.Description,
            command.Venue,
            command.StartsAt,
            command.EndsAt,
            command.Category,
            command.City);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
