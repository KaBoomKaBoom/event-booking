# API Gateway

> **Status:** Partial skeleton (roadmap phase 2, with rate limiting and routing wired ahead of schedule because YARP configuration is cheap to stand up). Cookie-session validation and Swagger aggregation are not implemented. Update this document in the same change set as every Gateway implementation change.

## Authoritative specification

See [API Gateway implementation specification](../implementation/06-api-gateway-specification.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [security specification](../implementation/11-security-specification.md).

## Architecture and ownership

Project: `src/Gateway/ApiGateway/EventBooking.Gateway.csproj` (ASP.NET Core Web API, `Yarp.ReverseProxy` 2.3.0, references `BuildingBlocks.Observability`/`BuildingBlocks.Contracts`). No controllers; the gateway is pure reverse proxy plus cross-cutting middleware.

`Program.cs`:
- `AddServiceObservability()`/`UseServiceObservability()` — correlation ID middleware (reads/generates `X-Correlation-Id`, echoes it on the response).
- `AddReverseProxy().LoadFromConfig(...)` — YARP routes/clusters loaded from the `ReverseProxy` configuration section (below).
- `AddRateLimiter` with a global fixed-window limiter keyed by `HttpContext.Connection.RemoteIpAddress`: 100 requests/60 seconds by default (`RateLimiting:PermitLimit`/`WindowSeconds`), returns 429 with a `Retry-After` header on rejection (NFR-16).
- `MapServiceHealthEndpoints()` and `MapReverseProxy()`.

Not yet implemented: cookie-session validation against Catalog & Identity, coarse route-level authorization policy, Swagger aggregation, and CORS policy enforcement (a `Cors:AllowedOrigins` config key exists but nothing reads it yet). These are roadmap phase 9 work.

## Route configuration

`appsettings.json` `ReverseProxy` section, matching [06-api-gateway-specification.md](../implementation/06-api-gateway-specification.md) exactly:

| Route | Cluster | Destination (Compose DNS name, env-overridable) |
|---|---|---|
| `/api/auth/{**catch-all}` | `catalog-identity` | `http://catalog-identity-api:8080` |
| `/api/events/{**catch-all}` | `catalog-identity` | same |
| `/api/festivals/{**catch-all}` | `catalog-identity` | same |
| `/api/bookings/{**catch-all}` | `booking` | `http://booking-api:8080` |
| `/api/tickets/{**catch-all}` | `booking` | same |
| `/api/payments/{**catch-all}` | `payment` | `http://payment-api:8080` |
| `/api/payment-methods` | `payment` | same |
| `/api/promo-codes/{**catch-all}` | `payment` | same |
| `/api/reports/{**catch-all}` | `notification-reporting` | `http://notification-reporting-api:8080` |
| `/api/notifications/{**catch-all}` | `notification-reporting` | same |

`/api/internal/*` is never configured as a route, so YARP has no way to forward it — internal isolation is structural, not just policy. Destination addresses are ordinary ASP.NET Core configuration (`ReverseProxy__Clusters__<id>__Destinations__destination1__Address`), overridable by environment variable; none are secrets.

## Entity definitions

The Gateway owns no business entities. Configuration objects are the `ReverseProxy` route/cluster config above and the `RateLimiting` section (`PermitLimit`, `WindowSeconds`).

## API endpoint reference

| Method/path | Classification | Behavior |
|---|---|---|
| `GET /health` | operational | Liveness only. |
| `GET /ready` | operational | Currently equivalent to healthy; no destination-reachability check registered yet. |
| every route in the table above | public, proxied | Forwarded to the matching cluster's destination with no added authentication, authorization, or request/response transformation yet. A downstream 4xx/5xx is passed through unchanged (YARP's default error mapping); the gateway does not yet produce its own Problem Details for upstream failures. |

Rate limiting: any client IP issuing more than `RateLimiting:PermitLimit` (100) requests inside `RateLimiting:WindowSeconds` (60) receives `429 Too Many Requests` with `Retry-After` set to the window length, for every route including proxied ones, enforced before the proxy handler runs.

## Important services

- YARP `ReverseProxy` (built-in) — routing/clustering, configured declaratively from `appsettings.json`.
- `AddRateLimiter` global limiter (built-in `Microsoft.AspNetCore.RateLimiting`) — fixed-window, per-IP, registered in `Program.cs`.
- `ServiceObservabilityExtensions` (`BuildingBlocks.Observability`) — correlation middleware and health checks, shared with every service.

Not implemented: cookie authentication validation, Swagger aggregation, coarse route authorization policy, upstream error-to-Problem-Details mapping.

## Runtime status and update log

- 2026-12-02 — Routing and rate limiting implemented ahead of the rest of the phase-2 skeleton; health/readiness and correlation wired. Partially covers NFR-16 (rate limiting: implemented and manually reviewable; lockout is Catalog's responsibility) and part of NFR-23 (correlation propagation exists).
- Known gaps: no cookie-session validation (NFR-14 not yet addressed here), no CORS enforcement, no Swagger aggregation, no gateway-level Problem Details mapping for upstream failures (NFR-13's "clear error" behavior is currently whatever YARP's default produces, not reviewed).
- Deferred verification: automated testing remains out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md). Rate-limit and routing behavior have not yet been exercised against a running stack.
