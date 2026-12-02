namespace EventBooking.CatalogIdentity.Domain.Users;

/// <summary>FR-03: the three platform roles. Server-side only; the client role is presentation.</summary>
public enum UserRole
{
    Attendee = 0,
    Organizer = 1,
    Administrator = 2,
}
