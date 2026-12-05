namespace EventBooking.CatalogIdentity.Application.Common;

/// <summary>Base type for failures the API layer maps to a specific HTTP status (CLAUDE.md "Security rules").</summary>
public abstract class CatalogApplicationException(string message) : Exception(message);

/// <summary>Maps to 401: missing/invalid credentials or session. Deliberately generic to avoid user enumeration.</summary>
public sealed class AuthenticationFailedException(string message = "Invalid email or password.") : CatalogApplicationException(message);

/// <summary>Maps to 401: account locked out after repeated failed login attempts (FR-01). The message is
/// human-readable (minutes remaining), not a raw ISO timestamp (docs/full-functional-test.md minor issue #3).</summary>
public sealed class AccountLockedOutException(DateTimeOffset until, DateTimeOffset now)
    : CatalogApplicationException(BuildMessage(until, now))
{
    public DateTimeOffset LockedUntil { get; } = until;

    private static string BuildMessage(DateTimeOffset until, DateTimeOffset now)
    {
        var minutesRemaining = Math.Max(1, (int)Math.Ceiling((until - now).TotalMinutes));
        return $"Account is locked due to repeated failed login attempts. Try again in {minutesRemaining} minute(s).";
    }
}

/// <summary>Maps to 403: caller does not own, or is not authorized to act on, the target resource.</summary>
public sealed class ForbiddenException(string message) : CatalogApplicationException(message);

/// <summary>Maps to 404: the requested resource does not exist (or is not visible to this caller).</summary>
public sealed class NotFoundException(string message) : CatalogApplicationException(message);

/// <summary>Maps to 409: a uniqueness or state/idempotency conflict (e.g. duplicate email).</summary>
public sealed class ConflictException(string message) : CatalogApplicationException(message);

/// <summary>Maps to 400: a request-shape failure that isn't a domain/state conflict (e.g. a too-short search term).</summary>
public sealed class ValidationFailedException(string message) : CatalogApplicationException(message);
