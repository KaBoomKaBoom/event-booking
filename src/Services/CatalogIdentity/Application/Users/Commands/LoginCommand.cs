namespace EventBooking.CatalogIdentity.Application.Users.Commands;

/// <summary>FR-02: cookie-only login.</summary>
public sealed record LoginCommand(string Email, string Password);

public sealed record LoginResult(
    Guid UserId,
    string Role,
    string SessionRawToken,
    DateTimeOffset SessionExpiresAt,
    string RefreshRawToken,
    DateTimeOffset RefreshExpiresAt);
