using EventBooking.BuildingBlocks.Observability;
using EventBooking.CatalogIdentity.Api.Contracts;
using EventBooking.CatalogIdentity.Application.Users.Commands;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>FR-01/FR-02: registration and cookie-only session lifecycle. See docs/components/catalog-identity-service.md.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    RegisterUserHandler registerHandler,
    LoginHandler loginHandler,
    RefreshSessionHandler refreshHandler,
    LogoutHandler logoutHandler,
    ICorrelationIdAccessor correlationIdAccessor) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await registerHandler.HandleAsync(
            new RegisterUserCommand(request.Email, request.Password, request.DisplayName, correlationIdAccessor.CorrelationId),
            cancellationToken);

        return Ok(new RegisterResponse(result.UserId));
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await loginHandler.HandleAsync(new LoginCommand(request.Email, request.Password), cancellationToken);

        AuthCookieWriter.WriteSession(Response, result.SessionRawToken, result.SessionExpiresAt);
        AuthCookieWriter.WriteRefresh(Response, result.RefreshRawToken, result.RefreshExpiresAt);
        AuthCookieWriter.WriteCsrf(Response, result.RefreshExpiresAt);

        return Ok(new LoginResponse(result.UserId, result.Role));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<LoginResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(AuthCookieWriter.RefreshCookieName, out var refreshRaw) || string.IsNullOrEmpty(refreshRaw))
        {
            return Unauthorized();
        }

        var result = await refreshHandler.HandleAsync(new RefreshSessionCommand(refreshRaw), cancellationToken);

        AuthCookieWriter.WriteSession(Response, result.SessionRawToken, result.SessionExpiresAt);
        AuthCookieWriter.WriteRefresh(Response, result.RefreshRawToken, result.RefreshExpiresAt);
        AuthCookieWriter.WriteCsrf(Response, result.RefreshExpiresAt);

        return Ok(new LoginResponse(result.UserId, result.Role));
    }

    [Authorize(AuthenticationSchemes = SessionCookieAuthenticationOptions.SchemeName)]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(SessionCookieAuthenticationOptions.DefaultCookieName, out var sessionRaw);
        Request.Cookies.TryGetValue(AuthCookieWriter.RefreshCookieName, out var refreshRaw);

        await logoutHandler.HandleAsync(new LogoutCommand(sessionRaw, refreshRaw), cancellationToken);
        AuthCookieWriter.ClearAll(Response);

        return NoContent();
    }
}
