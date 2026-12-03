namespace EventBooking.CatalogIdentity.Application.Users.Queries;

/// <summary>FR-05: admin lookup of a user by email, to discover who to approve as an Organizer.</summary>
public sealed record SearchUsersQuery(string EmailSubstring);

public sealed record UserSearchResultDto(
    Guid UserId,
    string Email,
    string DisplayName,
    string Role,
    bool OrganizerApproved);
