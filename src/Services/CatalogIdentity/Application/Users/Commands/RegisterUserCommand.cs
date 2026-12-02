namespace EventBooking.CatalogIdentity.Application.Users.Commands;

/// <summary>FR-01: self-service Attendee registration.</summary>
public sealed record RegisterUserCommand(string Email, string Password, string DisplayName, Guid CorrelationId);

public sealed record RegisterUserResult(Guid UserId);
