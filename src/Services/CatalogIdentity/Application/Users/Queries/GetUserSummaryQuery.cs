namespace EventBooking.CatalogIdentity.Application.Users.Queries;

/// <summary>Internal REST read for Booking's "active user" saga check and Notification's recipient lookup.</summary>
public sealed record GetUserSummaryQuery(Guid UserId);

public sealed record UserSummaryDto(Guid UserId, string Email, string Role, string Status);
