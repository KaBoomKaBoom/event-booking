using System.Net.Http.Json;

namespace EventBooking.Gateway.Identity;

public sealed record SessionValidationResult(bool Valid, Guid? UserId, string? Role, string? Status);

public interface ICatalogSessionValidationClient
{
    Task<SessionValidationResult> ValidateAsync(string rawSessionToken, CancellationToken cancellationToken);
}

/// <summary>
/// Calls Catalog & Identity's internal session-validate endpoint (06-api-gateway-specification.md:
/// "validates the secure session cookie against the Catalog session/authentication endpoint"). Registered
/// through <c>AddInternalRestClient</c>, so it already carries the correlation ID, the service credential,
/// and the shared 1s/2-retry/circuit-breaker Polly policy.
/// </summary>
public sealed class CatalogSessionValidationClient(HttpClient httpClient) : ICatalogSessionValidationClient
{
    public async Task<SessionValidationResult> ValidateAsync(string rawSessionToken, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "/api/internal/sessions/validate", new { rawSessionToken }, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new SessionValidationResult(false, null, null, null);
        }

        var result = await response.Content.ReadFromJsonAsync<SessionValidationResult>(cancellationToken);
        return result ?? new SessionValidationResult(false, null, null, null);
    }
}
