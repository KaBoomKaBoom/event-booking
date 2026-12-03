using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace EventBooking.CatalogIdentity.Infrastructure.Auth;

/// <summary>Bound from the "Cors" section, shared with the Gateway's own CORS allowlist config key.</summary>
public sealed class CsrfAllowedOriginsOptions
{
    public string[] AllowedOrigins { get; set; } = [];
}

/// <summary>
/// Double-submit-cookie CSRF protection plus an Origin/Referer check for cookie-authenticated
/// state-changing requests (security specification: "anti-CSRF tokens and origin checks"). The session
/// cookie is HttpOnly; the CSRF cookie is deliberately readable by JavaScript so the typed API
/// client can echo its value back in <see cref="HeaderName"/> on every unsafe request.
/// </summary>
public sealed class CsrfProtectionMiddleware(RequestDelegate next)
{
    public const string CookieName = "eb_csrf";
    public const string HeaderName = "X-Csrf-Token";

    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS" };

    public async Task InvokeAsync(HttpContext context, IOptions<CsrfAllowedOriginsOptions> originsOptions)
    {
        if (SafeMethods.Contains(context.Request.Method) || !context.Request.Cookies.ContainsKey(SessionCookieAuthenticationOptions.DefaultCookieName))
        {
            await next(context);
            return;
        }

        var hasCookie = context.Request.Cookies.TryGetValue(CookieName, out var cookieValue) && !string.IsNullOrEmpty(cookieValue);
        var hasHeader = context.Request.Headers.TryGetValue(HeaderName, out var headerValue) && headerValue == cookieValue;

        if (!hasCookie || !hasHeader || !IsAllowedOrigin(context, originsOptions.Value.AllowedOrigins))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { title = "CSRF validation failed.", status = 403 });
            return;
        }

        await next(context);
    }

    /// <summary>
    /// No allowlist configured (e.g. local dev without FRONTEND_ORIGIN set) means there is nothing to
    /// check against, so the request passes — deployed environments always set at least one origin
    /// (see docker-compose.yml's Cors__AllowedOrigins__0), making this the deliberately permissive case,
    /// not the common one.
    /// </summary>
    private static bool IsAllowedOrigin(HttpContext context, string[] allowedOrigins)
    {
        if (allowedOrigins.Length == 0)
        {
            return true;
        }

        var origin = context.Request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(origin)
            && context.Request.Headers.TryGetValue("Referer", out var referer)
            && Uri.TryCreate(referer.ToString(), UriKind.Absolute, out var refererUri))
        {
            origin = $"{refererUri.Scheme}://{refererUri.Authority}";
        }

        return !string.IsNullOrEmpty(origin) && allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
    }
}

public static class CsrfProtectionExtensions
{
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app) =>
        app.UseMiddleware<CsrfProtectionMiddleware>();

    /// <summary>Issues/refreshes the readable CSRF cookie alongside the opaque session cookie.</summary>
    public static void IssueCsrfCookie(this HttpResponse response, string value, DateTimeOffset expiresAt)
    {
        response.Cookies.Append(CsrfProtectionMiddleware.CookieName, value, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiresAt,
            Path = "/",
        });
    }
}
