namespace EventBooking.CatalogIdentity.Application.Users.Commands;

/// <summary>
/// Proposed default (docs/implementation/16-open-questions-and-assumptions.md): rotates the refresh
/// cookie and issues a fresh 15-minute session cookie on every call.
/// </summary>
public sealed record RefreshSessionCommand(string RefreshRawToken);

public sealed record RefreshSessionResult(
    Guid UserId,
    string Role,
    string SessionRawToken,
    DateTimeOffset SessionExpiresAt,
    string RefreshRawToken,
    DateTimeOffset RefreshExpiresAt);
