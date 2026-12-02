# Frontend Specification

## Boundary and structure

React + TypeScript + Vite is built into static assets and served by nginx. It calls only the Gateway over HTTPS; it never connects to service databases or RabbitMQ. Proposed structure: `app/` bootstrap/router, `features/auth`, `features/events`, `features/bookings`, `features/tickets`, `features/reports`, `features/admin`, `api/` typed client, `components/`, `state/`, `validation/`, and `accessibility/`.

## Session and security

Authentication uses cookies only. Login sets an opaque `HttpOnly`, `Secure`, `SameSite=Lax` session cookie with a 15-minute lifetime and an opaque `HttpOnly`, `Secure`, `SameSite=Strict` refresh cookie with a seven-day lifetime. The browser never receives or stores a JWT, bearer token, or authentication token in JavaScript-accessible storage. Refresh rotation/reuse detection is an open decision. State-changing requests use CSRF protection appropriate to cookie authentication (anti-CSRF token plus origin checks). Logout asks the server to revoke the session/refresh records and clears both cookies. Client role checks only shape the UI; services enforce authorization.

## Routes and workflows

Public pages browse/search events and view details. Auth pages register/login/refresh. Attendees reserve, review quote, pay, see booking status and tickets/QR; the main flow is at most five steps: select tickets, review/quote, pay, confirmation/tickets. Organizers manage draft events, ticket types, publish/cancel, and reports. Administrators manage accounts and platform statistics. Route guards handle loading and unauthenticated redirects.

## UX contract

Every request has loading, validation, empty, success and actionable error states. Reservation expiry shows a countdown based on server `expiresAt`; the client cannot extend it and refreshes state when it reaches zero. QR displays are readable and include a non-QR fallback code. Forms validate client-side for fast feedback and server-side errors remain authoritative. Use semantic HTML, keyboard access, visible focus, labels, adequate contrast, responsive tables, and layouts usable at 360px. Measure Lighthouse performance >=80 and accessibility >=85.

## API client

A typed client models Problem Details, pagination, money, booking status, events and tickets. It adds correlation IDs, handles 401 with one serialized refresh attempt, retries only safe transient reads, and never retries reservation/payment commands without an idempotency key. Abort stale reads. Do not expose secrets or provider details.

## Verification scope

Automated frontend tests, browser/E2E tests, accessibility automation, and Lighthouse runs are out of scope for the current project. Keep the documented manual behavior and responsive/accessibility requirements, but do not create test projects or claim measured scores.
