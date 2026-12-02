namespace EventBooking.CatalogIdentity.Domain.Users;

/// <summary>FR-05: an inactive/deactivated user cannot authenticate or reserve.</summary>
public enum UserStatus
{
    Active = 0,
    Inactive = 1,
}
