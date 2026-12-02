namespace EventBooking.CatalogIdentity.Domain.Users;

/// <summary>
/// Server-side record backing the opaque, 15-minute session cookie. The cookie itself carries only an
/// opaque identifier; this record stores a hash of it, never the raw value (security specification 11).
/// </summary>
public sealed class Session
{
    public Guid Id { get; private init; }
    public Guid UserId { get; private init; }
    public string TokenHash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }

    private Session() { }

    public static Session Create(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        TokenHash = tokenHash,
        ExpiresAt = now.Add(lifetime),
        CreatedAt = now,
    };

    public bool IsValid(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
