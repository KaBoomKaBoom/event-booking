namespace EventBooking.CatalogIdentity.Domain.Users;

/// <summary>
/// Server-side record backing the opaque, 7-day refresh cookie. Proposed default (pending confirmation,
/// docs/implementation/16-open-questions-and-assumptions.md "Cookie session storage, rotation/reuse
/// detection"): the token rotates on every refresh and a reused/revoked token revokes the whole family.
/// </summary>
public sealed class RefreshToken
{
    public Guid Id { get; private init; }
    public Guid UserId { get; private init; }
    public Guid FamilyId { get; private init; }
    public string TokenHash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public DateTimeOffset? RotatedAt { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }

    private RefreshToken() { }

    public static RefreshToken IssueNewFamily(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) =>
        Issue(userId, Guid.NewGuid(), tokenHash, now, lifetime);

    public RefreshToken IssueRotated(string tokenHash, DateTimeOffset now, TimeSpan lifetime) =>
        Issue(UserId, FamilyId, tokenHash, now, lifetime);

    private static RefreshToken Issue(Guid userId, Guid familyId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        FamilyId = familyId,
        TokenHash = tokenHash,
        ExpiresAt = now.Add(lifetime),
        CreatedAt = now,
    };

    public bool IsValid(DateTimeOffset now) => RevokedAt is null && RotatedAt is null && ExpiresAt > now;

    public void MarkRotated(Guid replacedByTokenId, DateTimeOffset now)
    {
        RotatedAt = now;
        ReplacedByTokenId = replacedByTokenId;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
