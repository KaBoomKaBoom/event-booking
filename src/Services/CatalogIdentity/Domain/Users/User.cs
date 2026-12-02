using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Users;

/// <summary>
/// Owns credentials, role, organizer approval, and lockout state (FR-01..FR-05, FR-16 "active user").
/// The password hash is produced by the Application-layer <c>IPasswordHasher</c> port; Domain never
/// implements or depends on a concrete hashing algorithm.
/// </summary>
public sealed class User
{
    private const int LockoutThresholdFailures = 5;
    private static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public Guid Id { get; private init; }
    public string NormalizedEmail { get; private init; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? Phone { get; private set; }
    public UserRole Role { get; private set; }
    public UserStatus Status { get; private set; }
    public bool OrganizerApproved { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LastFailedLoginAt { get; private set; }
    public DateTimeOffset? LockoutUntil { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }

    private User() { }

    /// <summary>FR-01: registers an Attendee. Organizer/Administrator accounts are promoted separately (FR-05).</summary>
    public static User Register(string normalizedEmail, string passwordHash, string displayName, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new DomainValidationException("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainValidationException("Password hash is required.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainValidationException("Display name is required.");
        }

        return new User
        {
            Id = Guid.NewGuid(),
            NormalizedEmail = normalizedEmail.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            DisplayName = displayName.Trim(),
            Role = UserRole.Attendee,
            Status = UserStatus.Active,
            OrganizerApproved = false,
            CreatedAt = now,
        };
    }

    public bool IsLockedOut(DateTimeOffset now) => LockoutUntil is { } until && until > now;

    public bool IsActive() => Status == UserStatus.Active;

    /// <summary>NFR-15/FR-01 lockout: 5 failures inside a rolling 15-minute window locks the account for 15 minutes.</summary>
    public void RecordFailedLogin(DateTimeOffset now)
    {
        var withinWindow = LastFailedLoginAt is { } last && now - last <= LockoutWindow;
        FailedLoginCount = withinWindow ? FailedLoginCount + 1 : 1;
        LastFailedLoginAt = now;

        if (FailedLoginCount >= LockoutThresholdFailures)
        {
            LockoutUntil = now.Add(LockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LastFailedLoginAt = null;
        LockoutUntil = null;
    }

    public void UpdateProfile(string displayName, string? phone)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainValidationException("Display name is required.");
        }

        DisplayName = displayName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
    }

    public void Deactivate() => Status = UserStatus.Inactive;

    public void Reactivate() => Status = UserStatus.Active;

    public void ApproveOrganizer()
    {
        Role = UserRole.Organizer;
        OrganizerApproved = true;
    }

    /// <summary>Startup seeding only (bootstraps the first Administrator; there is no self-service path to this role).</summary>
    public void PromoteToAdministrator() => Role = UserRole.Administrator;
}
