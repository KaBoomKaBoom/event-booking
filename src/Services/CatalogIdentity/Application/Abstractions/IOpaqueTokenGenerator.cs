namespace EventBooking.CatalogIdentity.Application.Abstractions;

/// <summary>
/// Generates the raw opaque value sent to the client in a cookie, and hashes any raw value for
/// server-side storage/lookup. The raw value is never persisted (security specification 11).
/// </summary>
public interface IOpaqueTokenGenerator
{
    (string RawValue, string Hash) Generate();

    string Hash(string rawValue);
}
