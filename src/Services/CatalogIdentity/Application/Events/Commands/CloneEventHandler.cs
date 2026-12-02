using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Events.Commands;

public sealed class CloneEventHandler(IEventRepository eventRepository, IUnitOfWork unitOfWork)
{
    public async Task<CloneEventResult> HandleAsync(CloneEventCommand command, CancellationToken cancellationToken)
    {
        var source = await eventRepository.GetForOwnerAsync(command.SourceEventId, command.CallerUserId, cancellationToken);

        var clone = source.Clone();
        clone.Reschedule(command.NewStartsAt, command.NewEndsAt);

        await eventRepository.AddAsync(clone, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CloneEventResult(clone.Id);
    }
}
