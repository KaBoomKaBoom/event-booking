using EventBooking.CatalogIdentity.Infrastructure.Auth;
using Microsoft.AspNetCore.Http;

namespace EventBooking.CatalogIdentity.Api.Contracts;

/// <summary>
/// Writes/clears the three cookies the auth endpoints own: the opaque HttpOnly session cookie, the
/// opaque HttpOnly refresh cookie, and the readable CSRF cookie. Authentication values are never
/// returned in a JSON body (security specification: "never expose authentication values to JavaScript").
/// </summary>
public static class AuthCookieWriter
{
    public const string RefreshCookieName = "eb_refresh";

    public static void WriteSession(HttpResponse response, string rawValue, DateTimeOffset expiresAt)
    {
        response.Cookies.Append(SessionCookieAuthenticationOptions.DefaultCookieName, rawValue, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiresAt,
            Path = "/",
        });
    }

    public static void WriteRefresh(HttpResponse response, string rawValue, DateTimeOffset expiresAt)
    {
        response.Cookies.Append(RefreshCookieName, rawValue, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = expiresAt,
            Path = "/",
        });
    }

    public static void WriteCsrf(HttpResponse response, DateTimeOffset expiresAt) =>
        response.IssueCsrfCookie(Convert.ToBase64String(Guid.NewGuid().ToByteArray()), expiresAt);

    public static void ClearAll(HttpResponse response)
    {
        response.Cookies.Delete(SessionCookieAuthenticationOptions.DefaultCookieName);
        response.Cookies.Delete(RefreshCookieName);
        response.Cookies.Delete(CsrfProtectionMiddleware.CookieName);
    }
}
