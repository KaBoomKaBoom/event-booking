using System.Security.Cryptography;
using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Infrastructure.Security;

/// <summary>
/// 256-bit random opaque cookie values, hashed with SHA-256 for server-side lookup/storage. The raw
/// value handed to the client is never persisted (security specification 11).
/// </summary>
public sealed class OpaqueTokenGenerator : IOpaqueTokenGenerator
{
    public (string RawValue, string Hash) Generate()
    {
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        return (raw, Hash(raw));
    }

    public string Hash(string rawValue) =>
        Convert.ToBase64String(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawValue)));
}
