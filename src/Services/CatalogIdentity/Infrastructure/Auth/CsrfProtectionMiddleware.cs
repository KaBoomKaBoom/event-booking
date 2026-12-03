using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.CatalogIdentity.Infrastructure.Auth;

/// <summary>
/// Double-submit-cookie CSRF protection for cookie-authenticated state-changing requests (security
/// specification: "CSRF protection to cookie-authenticated state-changing requests"). The session
/// cookie is HttpOnly; this second cookie is deliberately readable by JavaScript so the typed API
/// client can echo its value back in <see cref="HeaderName"/> on every unsafe request.
/// </summary>
public sealed class CsrfProtectionMiddleware(RequestDelegate next)
{
    public const string CookieName = "eb_csrf";
    public const string HeaderName = "X-Csrf-Token";

    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD", "OPTIONS" };

    public async Task InvokeAsync(HttpContext context)
    {
        if (SafeMethods.Contains(context.Request.Method) || !context.Request.Cookies.ContainsKey(SessionCookieAuthenticationOptions.DefaultCookieName))
        {
            await next(context);
            return;
        }

        var hasCookie = context.Request.Cookies.TryGetValue(CookieName, out var cookieValue) && !string.IsNullOrEmpty(cookieValue);
        var hasHeader = context.Request.Headers.TryGetValue(HeaderName, out var headerValue) && headerValue == cookieValue;

        if (!hasCookie || !hasHeader)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { title = "CSRF validation failed.", status = 403 });
            return;
        }

        await next(context);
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
