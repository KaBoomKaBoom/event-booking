# API Gateway Specification

## Responsibilities

YARP is the single public API entry point. It validates the secure session cookie against the Catalog session/authentication endpoint or shared cookie-validation mechanism, adds or accepts a validated correlation ID, applies 100 requests/minute/IP rate limiting, forwards authenticated user context, aggregates Swagger links, and maps upstream failures without leaking internals. It owns no business data and performs no business authorization beyond coarse route policy; the owning service rechecks role, ownership and state.

## Routes

| Route | Destination | Gateway policy |
|---|---|---|
| `/api/auth/*` | Catalog & Identity | register/login public; refresh cookie protected by CSRF policy |
| `/api/events/*` | Catalog & Identity | reads public for published events; writes require service ownership checks |
| `/api/bookings/*` | Booking | authenticated attendee/owner |
| `/api/tickets/*` | Booking | authenticated attendee/authorized scanner |
| `/api/payments/*` | Payment | authenticated; quote internal service route, not public unless approved |
| `/api/payment-methods` | Payment | authenticated/public listing as approved |
| `/api/promo-codes/*` | Payment | organizer ownership/admin |
| `/api/reports/*` | Notification & Reporting | organizer owns event; admin platform scope |
| `/api/notifications/*` | Notification & Reporting | authenticated self-service |

Source-defined endpoints include `POST /api/auth/register`, `/login`, `/refresh`; `GET /api/events`, `/api/events/{id}`; event `POST`, `PUT`, publish/cancel/clone; festival create/add-event; booking create/mine/detail/cancel; ticket scan; payment quote/detail/payment-methods; promo create/list; report sales/attendance; and notification preferences. Exact DTOs not present in the source are proposed in service documents.

## Operational behavior

Destination addresses are configuration/service-discovery values, not hard-coded source changes. Use per-route timeouts, propagate correlation/trace headers, return 502/503 for unavailable upstreams, and expose `/health` and `/ready`. Services remain inaccessible from the host except where Compose explicitly exposes diagnostics. Rate-limit responses are 429 with `Retry-After`. Swagger aggregation is a development/documentation feature and must not bypass auth.

## Verification scope

Automated gateway and security tests are out of scope for the current project. Preserve the implementation requirements for routing, cookie expiry, header propagation, wrong-role 403, 100/minute limiting, 429 responses, upstream timeout, correlation, health/readiness, and private-network isolation without creating test projects or claiming executed security results.
