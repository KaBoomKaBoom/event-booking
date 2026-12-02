using System.Security.Claims;
using System.Text.Encodings.Web;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBooking.CatalogIdentity.Infrastructure.Auth;

public sealed class SessionCookieAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string SchemeName = "CatalogSession";
    public const string DefaultCookieName = "eb_session";

    /// <summary>Opaque, secure, HttpOnly; never readable from JavaScript (security specification).</summary>
    public string CookieName { get; set; } = DefaultCookieName;
}

/// <summary>
/// Validates the opaque 15-minute session cookie against the Sessions table on every request and
/// builds the <see cref="ClaimsPrincipal"/> controllers authorize against. There is no JWT: the cookie
/// carries only an unguessable identifier, and every claim is re-derived server-side on each call.
/// </summary>
public sealed class SessionCookieAuthenticationHandler(
    IOptionsMonitor<SessionCookieAuthenticationOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    CatalogDbContext dbContext,
    IOpaqueTokenGenerator tokenGenerator,
    IClock clock)
    : AuthenticationHandler<SessionCookieAuthenticationOptions>(options, loggerFactory, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(Options.CookieName, out var raw) || string.IsNullOrEmpty(raw))
        {
            return AuthenticateResult.NoResult();
        }

        var hash = tokenGenerator.Hash(raw);
        var session = await dbContext.Sessions.AsNoTracking().SingleOrDefaultAsync(s => s.TokenHash == hash);
        if (session is null || !session.IsValid(clock.UtcNow))
        {
            return AuthenticateResult.Fail("Session is invalid or has expired.");
        }

        var user = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == session.UserId);
        if (user is null || !user.IsActive())
        {
            return AuthenticateResult.Fail("Account is inactive.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(ClaimTypes.Email, user.NormalizedEmail),
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
