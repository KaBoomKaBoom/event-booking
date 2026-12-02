using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;

namespace EventBooking.CatalogIdentity.Application.Users.Commands;

public sealed class ApproveOrganizerHandler(IUserRepository userRepository, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(ApproveOrganizerCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        user.ApproveOrganizer();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
