# API Gateway

> **Status:** Routing, rate limiting, cookie-session validation/forwarding, coarse route-level authorization policy, CORS enforcement, and upstream-failure Problem Details mapping are implemented (roadmap phases 2, 4, and the non-Swagger part of phase 9). Swagger aggregation remains deferred — out of scope for the current phase by explicit decision. Update this document in the same change set as every Gateway implementation change.

## Authoritative specification

See [API Gateway implementation specification](../implementation/06-api-gateway-specification.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [security specification](../implementation/11-security-specification.md).

## Architecture and ownership

Project: `src/Gateway/ApiGateway/EventBooking.Gateway.csproj` (ASP.NET Core Web API, `Yarp.ReverseProxy` 2.3.0, references `BuildingBlocks.Observability`/`BuildingBlocks.Contracts`). No controllers; the gateway is pure reverse proxy plus cross-cutting middleware.

`Program.cs`:
- `AddServiceObservability()`/`UseServiceObservability()` — correlation ID middleware (reads/generates `X-Correlation-Id`, echoes it on the response).
- `AddReverseProxy().LoadFromConfig(...)` — YARP routes/clusters loaded from the `ReverseProxy` configuration section (below).
- `AddRateLimiter` with a global fixed-window limiter keyed by `HttpContext.Connection.RemoteIpAddress`: 100 requests/60 seconds by default (`RateLimiting:PermitLimit`/`WindowSeconds`), returns 429 with a `Retry-After` header on rejection (NFR-16).
- `AddInternalServiceCredentials()` + `AddInternalRestClient<ICatalogSessionValidationClient, CatalogSessionValidationClient>(..., "ServiceCredentials:CatalogBaseUrl")` — the Gateway's own outbound internal-REST client to Catalog, carrying the shared service credential and the standard 1s/2-retry/circuit-breaker Polly policy.
- `UseCors()` — a default CORS policy built from `Cors:AllowedOrigins` (`AllowCredentials()` combined with `WithOrigins(...)`, never a wildcard, since credentialed requests cannot use `AllowAnyOrigin()`). In Compose this is populated from `FRONTEND_ORIGIN` via `Cors__AllowedOrigins__0`; the frontend is normally same-origin through nginx's `/api/` proxy, so this only matters for a browser calling the Gateway directly.
- `UseUserContextForwarding()` (`Identity/UserContextForwardingMiddleware`, phase 4) — runs on every request, before the proxy: strips any client-supplied `X-Authenticated-User-*` headers (anti-spoofing), then if the `eb_session` cookie is present calls Catalog's `POST /api/internal/sessions/validate` and, on a valid session, sets `X-Authenticated-User-Id`/`X-Authenticated-User-Role`/`X-Authenticated-User-Status` on the request before YARP forwards it downstream. This is the "validates the secure session cookie against the Catalog session/authentication endpoint... forwards authenticated user context" behavior from `06-api-gateway-specification.md`. An invalid/missing/expired session simply forwards with no identity headers — the Gateway never rejects at this layer; the owning service still enforces 401/403 itself (CLAUDE.md "Gateway authentication does not replace service-level authorization").
- `UseRouteAuthorization()` (`Identity/RouteAuthorizationMiddleware`, phase 9) — the Gateway's coarse route policy. An ordered, first-match-wins table maps each route prefix (plus an optional HTTP method filter) to `Public`/`Authenticated`/`Organizer`/`Administrator`, matching the "Gateway policy" column of `06-api-gateway-specification.md`'s route table: `/api/auth/*` and `/api/payment-methods` are public; `GET /api/events|festivals` is public, any other verb on those paths requires `Organizer`; `/api/admin/*` requires `Administrator`; `/api/promo-codes/*` and `/api/reports/*` require `Organizer`; `/api/bookings|tickets|payments|notifications/*` require any authenticated session. Anything under `/api/*` not in the table defaults to `Authenticated` (fail closed); anything outside `/api/*` (health/readiness probes) is always public. Missing/invalid identity → 401; insufficient role → 403, both as the shared `ProblemResponse` shape. This is deliberately coarse — it reads only the forwarded identity headers, so it cannot see ownership (e.g. "does this organizer own this event") or fine-grained business state; the owning service still rechecks those (CLAUDE.md "Gateway authentication does not replace service-level authorization").
- `UseUpstreamErrorMapping()` (`ErrorHandling/UpstreamErrorMappingMiddleware`, phase 9) — runs immediately before `MapReverseProxy`; when YARP's own handling of an unreachable/timed-out destination produces a 502/503/504 with no body yet written, rewrites it to the shared `ProblemResponse` shape (`code: "dependency_unavailable"`) instead of leaking YARP's default empty/internal response, per `06-api-gateway-specification.md` "maps upstream failures without leaking internals". Skipped if the response has already started (YARP occasionally streams a partial body before failing).
- `MapServiceHealthEndpoints()` and `MapReverseProxy()`.

Not yet implemented: Swagger aggregation (explicitly deferred — see "Known gaps").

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
| every route in the table above | proxied, coarse policy enforced | Forwarded to the matching cluster's destination once `RouteAuthorizationMiddleware` allows the request (see "Architecture and ownership"). A downstream 4xx is passed through unchanged (the owning service's own Problem Details); a downstream 502/503/504 (unreachable/timed-out destination) is rewritten to the shared `ProblemResponse` shape by `UpstreamErrorMappingMiddleware`. |

Rate limiting: any client IP issuing more than `RateLimiting:PermitLimit` (100) requests inside `RateLimiting:WindowSeconds` (60) receives `429 Too Many Requests` with `Retry-After` set to the window length, for every route including proxied ones, enforced before the proxy handler runs.

## Important services

- YARP `ReverseProxy` (built-in) — routing/clustering, configured declaratively from `appsettings.json`.
- `AddRateLimiter` global limiter (built-in `Microsoft.AspNetCore.RateLimiting`) — fixed-window, per-IP, registered in `Program.cs`.
- `UserContextForwardingMiddleware` + `CatalogSessionValidationClient` (`Identity/`, phase 4) — cookie-to-trusted-header identity forwarding; see "Architecture and ownership" above.
- `RouteAuthorizationMiddleware` (`Identity/`, phase 9) — coarse route policy; see "Architecture and ownership" above.
- `UpstreamErrorMappingMiddleware` (`ErrorHandling/`, phase 9) — upstream 502/503/504 to `ProblemResponse` mapping; see "Architecture and ownership" above.
- `ServiceObservabilityExtensions`/`ServiceCredentialExtensions` (`BuildingBlocks.Observability`) — correlation middleware, health checks, and the outbound service-credential handler, shared with every service.

Not implemented: Swagger aggregation.

## Configuration

| Key | Purpose |
|---|---|
| `ServiceCredentials:Inbound` | Shared secret this Gateway sends on its outbound call to Catalog's `/api/internal/*`. The Gateway has no inbound `/api/internal/*` endpoints of its own, so it never calls `UseServiceCredentialValidation()`. |
| `ServiceCredentials:CatalogBaseUrl` | Destination for the session-validation client (Compose DNS name `http://catalog-identity-api:8080`). |
| `Cors:AllowedOrigins` (array) | Origin allow-list for the default CORS policy. Compose sets index `0` from `FRONTEND_ORIGIN` (`deploy/.env`, default `http://localhost:8080`). |

## Requirement coverage

Covers NFR-16 (rate limiting), part of NFR-23 (correlation propagation), part of NFR-13 (upstream dependency failures now return a clear `ProblemResponse` instead of YARP's default body), and the Gateway's share of NFR-14 (cookie-session validation) via `UserContextForwardingMiddleware` — though the *rejection* behavior for an invalid session on the owning service's own business rules (ownership, state) is intentionally left to that service, not enforced at the Gateway, per CLAUDE.md "Gateway authentication does not replace service-level authorization". `RouteAuthorizationMiddleware` covers the Gateway's own 401/403 share of that requirement for coarse, route-level access.

## Known gaps

- Trust boundary for the forwarded identity headers rests on network isolation (only the Gateway is published outside `app-net` in `deploy/docker-compose.yml`; downstream services are not independently reachable). Verified manually against the running Compose stack (2026-12-02): `GET /api/events` returns 200 unauthenticated, `POST /api/events` and `GET /api/bookings/mine` return 401 with no session cookie, `GET /health` is public.
- No Swagger aggregation (explicit scope decision — not building an interactive OpenAPI UI or a Gateway-side aggregation route in this slice; each service still exposes its own raw `/openapi/v1.json` in Development only, unreachable from outside the Compose network).
- `RouteAuthorizationMiddleware`'s table is coarse by design: it cannot express "organizer owns this specific event" or "this ticket type belongs to this organizer's event" — those remain service-level checks. If a future route needs a policy not in the table, it silently defaults to `Authenticated`, which is fail-closed but may be stricter than intended; new routes should get an explicit table entry rather than relying on the default.
- `UpstreamErrorMappingMiddleware`'s skip-if-`HasStarted` behavior has not been exercised against a real partial-body YARP failure (only against a full outage, where it rewrites cleanly) — see "Deferred verification".

## Runtime status and update log

- 2026-12-03 — Phase 10 (H6) rate-limit gate measured live: 105 sequential `GET /api/events` requests from one IP within one window returned `200` for the first 100 and `429` with `Retry-After: 60` from the 101st onward, matching NFR-16's 100-req/min default exactly. Correlation-propagation gap found and fixed during the same pass (see `docs/components/booking-service.md`'s 2026-12-03 entry) — the correlation ID now actually appears in this service's own console log lines (YARP's "Proxying to..."/"Received..." entries), not just on the wire.
- 2026-12-02 — Routing and rate limiting implemented ahead of the rest of the phase-2 skeleton; health/readiness and correlation wired.
- 2026-12-02 — Phase 4: added `UserContextForwardingMiddleware`, giving every downstream service a trusted (gateway-asserted) caller identity without any service needing to validate the session cookie itself except Catalog, which still does so independently for its own endpoints.
- 2026-12-02 — Phase 9 (minus Swagger, by explicit scope decision): added `RouteAuthorizationMiddleware` (coarse route policy), `UseCors()` wired to the previously-unread `Cors:AllowedOrigins` config, and `UpstreamErrorMappingMiddleware` (502/503/504 → `ProblemResponse`). Manually verified against the running Compose stack: public/authenticated/role-gated routes behave as documented above.
- Deferred verification: automated testing remains out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md). CORS preflight behavior and the upstream-error middleware's partial-body skip path have not been exercised against a running stack — verified by `dotnet build` (0 warnings), manual code reading, and the manual curl checks above only.
