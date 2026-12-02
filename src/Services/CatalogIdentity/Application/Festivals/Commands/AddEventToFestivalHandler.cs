using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Application.Festivals.Commands;

public sealed class AddEventToFestivalHandler(
    IFestivalRepository festivalRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(AddEventToFestivalCommand command, CancellationToken cancellationToken)
    {
        var festival = await festivalRepository.GetByIdAsync(command.FestivalId, cancellationToken)
            ?? throw new NotFoundException("Festival not found.");

        if (!festival.IsOwnedBy(command.CallerUserId))
        {
            throw new ForbiddenException("You do not own this festival.");
        }

        var @event = await eventRepository.GetForOwnerAsync(command.EventId, command.CallerUserId, cancellationToken);

        festival.AddItem(new SingleEvent(@event));
        await festivalRepository.AddItemAsync(festival.Id, @event.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
