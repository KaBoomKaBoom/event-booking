namespace EventBooking.CatalogIdentity.Api.Contracts;

public sealed record UserSearchResultResponse(
    Guid UserId,
    string Email,
    string DisplayName,
    string Role,
    bool OrganizerApproved);
