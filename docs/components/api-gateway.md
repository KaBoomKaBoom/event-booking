# API Gateway

> **Status:** Routing, rate limiting, and cookie-session validation/forwarding are implemented (roadmap phase 2 + phase 4). Coarse route-level authorization policy and Swagger aggregation are not implemented. Update this document in the same change set as every Gateway implementation change.

## Authoritative specification

See [API Gateway implementation specification](../implementation/06-api-gateway-specification.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [security specification](../implementation/11-security-specification.md).

## Architecture and ownership

Project: `src/Gateway/ApiGateway/EventBooking.Gateway.csproj` (ASP.NET Core Web API, `Yarp.ReverseProxy` 2.3.0, references `BuildingBlocks.Observability`/`BuildingBlocks.Contracts`). No controllers; the gateway is pure reverse proxy plus cross-cutting middleware.

`Program.cs`:
- `AddServiceObservability()`/`UseServiceObservability()` — correlation ID middleware (reads/generates `X-Correlation-Id`, echoes it on the response).
- `AddReverseProxy().LoadFromConfig(...)` — YARP routes/clusters loaded from the `ReverseProxy` configuration section (below).
- `AddRateLimiter` with a global fixed-window limiter keyed by `HttpContext.Connection.RemoteIpAddress`: 100 requests/60 seconds by default (`RateLimiting:PermitLimit`/`WindowSeconds`), returns 429 with a `Retry-After` header on rejection (NFR-16).
- `AddInternalServiceCredentials()` + `AddInternalRestClient<ICatalogSessionValidationClient, CatalogSessionValidationClient>(..., "ServiceCredentials:CatalogBaseUrl")` — the Gateway's own outbound internal-REST client to Catalog, carrying the shared service credential and the standard 1s/2-retry/circuit-breaker Polly policy.
- `UseUserContextForwarding()` (`Identity/UserContextForwardingMiddleware`, phase 4) — runs on every request, before the proxy: strips any client-supplied `X-Authenticated-User-*` headers (anti-spoofing), then if the `eb_session` cookie is present calls Catalog's `POST /api/internal/sessions/validate` and, on a valid session, sets `X-Authenticated-User-Id`/`X-Authenticated-User-Role`/`X-Authenticated-User-Status` on the request before YARP forwards it downstream. This is the "validates the secure session cookie against the Catalog session/authentication endpoint... forwards authenticated user context" behavior from `06-api-gateway-specification.md`. An invalid/missing/expired session simply forwards with no identity headers — the Gateway never rejects at this layer; the owning service still enforces 401/403 itself (CLAUDE.md "Gateway authentication does not replace service-level authorization").
- `MapServiceHealthEndpoints()` and `MapReverseProxy()`.

Not yet implemented: coarse route-level authorization policy, Swagger aggregation, and CORS policy enforcement (a `Cors:AllowedOrigins` config key exists but nothing reads it yet). These are roadmap phase 9 work.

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
- `UserContextForwardingMiddleware` + `CatalogSessionValidationClient` (`Identity/`, phase 4) — cookie-to-trusted-header identity forwarding; see "Architecture and ownership" above.
- `ServiceObservabilityExtensions`/`ServiceCredentialExtensions` (`BuildingBlocks.Observability`) — correlation middleware, health checks, and the outbound service-credential handler, shared with every service.

Not implemented: Swagger aggregation, coarse route authorization policy, upstream error-to-Problem-Details mapping.

## Configuration

| Key | Purpose |
|---|---|
| `ServiceCredentials:Inbound` | Shared secret this Gateway sends on its outbound call to Catalog's `/api/internal/*`. The Gateway has no inbound `/api/internal/*` endpoints of its own, so it never calls `UseServiceCredentialValidation()`. |
| `ServiceCredentials:CatalogBaseUrl` | Destination for the session-validation client (Compose DNS name `http://catalog-identity-api:8080`). |

## Requirement coverage

Covers NFR-16 (rate limiting), part of NFR-23 (correlation propagation), and the Gateway's share of NFR-14 (cookie-session validation) via `UserContextForwardingMiddleware` — though the *rejection* behavior for an invalid session (401) is intentionally left to the owning service, not enforced at the Gateway, per CLAUDE.md "Gateway authentication does not replace service-level authorization".

## Known gaps

- Trust boundary for the forwarded identity headers rests on network isolation (only the Gateway is published outside `app-net` in `deploy/docker-compose.yml`; downstream services are not independently reachable). This has not been verified against a running Compose stack — see "Deferred verification".
- No CORS enforcement, no Swagger aggregation, no gateway-level Problem Details mapping for upstream failures (NFR-13's "clear error" behavior is currently whatever YARP's default produces, not reviewed), no coarse route-level authorization policy.

## Runtime status and update log

- 2026-12-02 — Routing and rate limiting implemented ahead of the rest of the phase-2 skeleton; health/readiness and correlation wired.
- 2026-12-02 — Phase 4: added `UserContextForwardingMiddleware`, giving every downstream service a trusted (gateway-asserted) caller identity without any service needing to validate the session cookie itself except Catalog, which still does so independently for its own endpoints.
- Deferred verification: automated testing remains out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md). Rate-limit, routing, and identity-forwarding behavior have not yet been exercised against a running stack — verified by `dotnet build` (0 warnings) and manual code reading only.
