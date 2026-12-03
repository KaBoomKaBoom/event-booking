using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Users.Queries;

public sealed class SearchUsersHandler(IUserRepository userRepository)
{
    public const int MinSearchLength = 2;
    public const int ResultLimit = 25;

    public async Task<IReadOnlyList<UserSearchResultDto>> HandleAsync(SearchUsersQuery query, CancellationToken cancellationToken)
    {
        var substring = query.EmailSubstring.Trim().ToLowerInvariant();
        if (substring.Length < MinSearchLength)
        {
            throw new ValidationFailedException($"Search text must be at least {MinSearchLength} characters.");
        }

        var users = await userRepository.SearchByEmailAsync(substring, ResultLimit, cancellationToken);
        return users.Select(ToDto).ToList();
    }

    private static UserSearchResultDto ToDto(User user) => new(
        user.Id, user.NormalizedEmail, user.DisplayName, user.Role.ToString(), user.OrganizerApproved);
}
