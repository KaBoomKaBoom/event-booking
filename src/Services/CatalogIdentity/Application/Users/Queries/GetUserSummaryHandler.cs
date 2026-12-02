using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;

namespace EventBooking.CatalogIdentity.Application.Users.Queries;

public sealed class GetUserSummaryHandler(IUserRepository userRepository)
{
    public async Task<UserSummaryDto> HandleAsync(GetUserSummaryQuery query, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        return new UserSummaryDto(user.Id, user.NormalizedEmail, user.Role.ToString(), user.Status.ToString());
    }
}
