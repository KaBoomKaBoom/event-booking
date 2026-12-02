namespace EventBooking.CatalogIdentity.Application.Common;

/// <summary>CLAUDE.md "Mandatory business invariants": fixed opaque cookie lifetimes.</summary>
public static class AuthPolicy
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(7);
}
