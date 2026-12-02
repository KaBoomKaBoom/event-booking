using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Festivals;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Festivals.Commands;

public sealed class CreateFestivalHandler(
    IUserRepository userRepository,
    IFestivalRepository festivalRepository,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<CreateFestivalResult> HandleAsync(CreateFestivalCommand command, CancellationToken cancellationToken)
    {
        var owner = await userRepository.GetByIdAsync(command.OwnerId, cancellationToken)
            ?? throw new ForbiddenException("Only an approved organizer can create festivals.");

        if (!owner.IsActive() || owner.Role != UserRole.Organizer || !owner.OrganizerApproved)
        {
            throw new ForbiddenException("Only an approved organizer can create festivals.");
        }

        var festival = Festival.Create(owner.Id, command.Title, clock.UtcNow);
        await festivalRepository.AddAsync(festival, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateFestivalResult(festival.Id);
    }
}
