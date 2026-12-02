namespace EventBooking.CatalogIdentity.Application.Abstractions;

/// <summary>PBKDF2/BCrypt (>=100,000 iterations) adapter, implemented in Infrastructure (NFR-15).</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}
