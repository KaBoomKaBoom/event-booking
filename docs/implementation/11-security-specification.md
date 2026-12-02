# Security Specification

## Identity and cookies

Catalog stores only salted slow password hashes using PBKDF2 or BCrypt at least 100,000 iterations or equivalent. Normalize unique emails. Enforce minimum strength and server-side validation. Lock an account after five failed logins within 15 minutes and return non-enumerating login errors. The opaque session cookie lifetime is 15 minutes; the opaque refresh cookie lifetime is seven days. Cookie encryption/data-protection keys and cookie settings are configuration secrets, never repository values.

The server stores hashes of opaque session and refresh identifiers. The session cookie is `HttpOnly`, `Secure`, `SameSite=Lax`; the refresh cookie is `HttpOnly`, `Secure`, `SameSite=Strict`, scoped to the refresh endpoint. Rotation, revocation and reuse detection are proposed defaults requiring confirmation. Cookie-authenticated state-changing requests use anti-CSRF tokens and origin checks. Logout/revocation invalidates the server-side records. Gateway and services validate the cookie-backed session; services enforce ownership and role claims. No JWT or bearer token exists in this design.

## Request and data protection

Validate every body, route, query and uploaded/export parameter. Use parameterized EF queries only; no SQL concatenation. Apply CORS to the known frontend origin. Redact tokens, passwords, provider payloads, payment test credentials and personal data from logs. Do not process/store real card data. Keep service databases private and secrets in environment/secret injection.

## Authorization matrix

Attendees access their own bookings/tickets/preferences. Organizers manage only approved/owned events, ticket types and reports. Administrators manage accounts and platform statistics. Scanner authorization is explicit and server-side. Gateway provides coarse authentication/rate limiting; service authorization remains authoritative.

## Verification

Automated security testing, secret scanning, dependency scanning, and OWASP ZAP are out of scope for the current project. Implementation review must still verify 401 without a valid cookie, 403 for wrong role/ownership, cookie expiry, lockout, 429 above 100 requests/min/IP, HTTPS, cookie attributes, CSRF protection, and redacted logs.
