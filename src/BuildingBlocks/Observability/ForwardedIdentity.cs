using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBooking.BuildingBlocks.Observability;

/// <summary>
/// Header names the Gateway's identity-forwarding middleware sets (see
/// <c>src/Gateway/ApiGateway/Identity/UserContextForwardingMiddleware.cs</c>). Must match exactly —
/// duplicated as plain string constants rather than shared via a project reference, since the Gateway
/// is not a dependency any business service may take.
/// </summary>
public static class ForwardedIdentityHeaders
{
    public const string UserId = "X-Authenticated-User-Id";
    public const string Role = "X-Authenticated-User-Role";
    public const string Status = "X-Authenticated-User-Status";
}

public sealed class ForwardedIdentityAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string SchemeName = "ForwardedIdentity";
}

/// <summary>
/// Trusts the identity the Gateway already validated against Catalog's session endpoint and forwarded
/// as headers (CLAUDE.md "Gateway authentication does not replace service-level authorization" — this
/// only establishes WHO is calling; every handler still independently rechecks role/ownership/business
/// state). Reachability is the trust boundary: only the Gateway is published outside the Compose
/// network, so these headers cannot arrive from an untrusted direct caller in the deployed topology.
/// </summary>
public sealed class ForwardedIdentityAuthenticationHandler(
    IOptionsMonitor<ForwardedIdentityAuthenticationOptions> options, ILoggerFactory loggerFactory, UrlEncoder encoder)
    : AuthenticationHandler<ForwardedIdentityAuthenticationOptions>(options, loggerFactory, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ForwardedIdentityHeaders.UserId, out var userIdHeader) || !Guid.TryParse(userIdHeader, out var userId))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var role = Request.Headers[ForwardedIdentityHeaders.Role].ToString();
        var status = Request.Headers[ForwardedIdentityHeaders.Status].ToString();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role),
            new Claim("user_status", status),
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
