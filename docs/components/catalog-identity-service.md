# Catalog & Identity Service

> **Status:** Repository skeleton only (roadmap phase 2). No business logic, entities, migrations, or endpoints exist yet. Update this document in the same change set as every Catalog & Identity implementation change.

## Authoritative specification

See [Catalog & Identity implementation specification](../implementation/07-catalog-identity-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md).

## Architecture and ownership

Created project structure under `src/Services/CatalogIdentity/`:

- `Domain/EventBooking.CatalogIdentity.Domain.csproj` — class library, no project references, no framework references. Empty; will hold `User`, `Event`, `TicketType`, `Festival` aggregates and invariants (phase 4).
- `Application/EventBooking.CatalogIdentity.Application.csproj` — class library, references `Domain` only. Empty; will hold commands/queries/ports.
- `Infrastructure/EventBooking.CatalogIdentity.Infrastructure.csproj` — class library, references `Domain`, `Application`, and `BuildingBlocks.Contracts`/`BuildingBlocks.Observability`. Empty; will hold the EF Core `DbContext`, Redis cache-aside adapter, RabbitMQ notification publisher, and the Booking internal-REST client.
- `Api/EventBooking.CatalogIdentity.Api.csproj` — ASP.NET Core Web API (`Microsoft.NET.Sdk.Web`), references `Application`, `Domain`, `Infrastructure`, `BuildingBlocks.Observability`. Composition root is `Program.cs`.

Dependency direction matches `API -> Application -> Domain`, `Infrastructure -> Application/Domain`, verified by `dotnet build` (zero warnings). No cross-service project reference exists.

`Program.cs` currently: registers controllers (none defined yet) and OpenAPI, calls `AddServiceObservability()`/`UseServiceObservability()` (correlation ID middleware + health-check registration), `AddInternalServiceCredentials()`/`UseServiceCredentialValidation()` (rejects any request under `ServiceCredentials:InternalPathPrefix`, default `/api/internal`, lacking the shared `X-Service-Credential` header — see `BuildingBlocks.Observability` `ServiceCredentials.cs`), and maps `/health`/`/ready`. No authentication, no DbContext, no Redis, no RabbitMQ publisher are wired yet — those are phase 4 work. No `/api/internal/*` route exists yet for this middleware to actually protect; it is in place ahead of the endpoints it will guard.

`appsettings.json` declares configuration keys (empty placeholder values, overridden by Compose environment variables, no secrets committed): `ConnectionStrings:CatalogDb`, `Redis:ConnectionString`, `RabbitMq:HostName`/`QueueName`, `Cookies:SessionLifetimeMinutes` (15)/`RefreshLifetimeDays` (7), `ServiceCredentials:Inbound`/`BookingBaseUrl`, `Cors:AllowedOrigins`.

`Dockerfile` is a multi-stage build (`mcr.microsoft.com/dotnet/sdk:10.0` build stage, `mcr.microsoft.com/dotnet/aspnet:10.0` runtime stage with `curl` installed for the Compose healthcheck, non-root `appuser`), context is the repository root.

## Entity definitions

None implemented yet. Planned entities (`Users`, `RefreshTokens`, `Events`, `TicketTypes`, `Festivals`/`FestivalItems`, `NotificationOutbox`) are specified in [07-catalog-identity-service.md](../implementation/07-catalog-identity-service.md) and not yet created as EF Core types; no migrations exist.

## API endpoint reference

None implemented yet beyond infrastructure endpoints:

| Method/path | Classification | Behavior |
|---|---|---|
| `GET /health` | operational | Liveness; always returns healthy once the process is up. No dependency checks. |
| `GET /ready` | operational | Readiness; currently equivalent to healthy because no readiness-tagged health checks are registered yet (database/Redis/RabbitMQ checks are phase 3/4 work). |

No business public or internal endpoint exists.

## Important services

- `ServiceObservabilityExtensions.AddServiceObservability`/`UseServiceObservability`/`MapServiceHealthEndpoints` (`BuildingBlocks.Observability`) — registers `ICorrelationIdAccessor`, the correlation middleware, and the health-check pipeline. Shared across every service and the gateway.
- `ServiceCredentialExtensions.AddInternalServiceCredentials`/`UseServiceCredentialValidation` (`BuildingBlocks.Observability`) — binds `ServiceCredentials` configuration and rejects unauthenticated internal-path requests with a 401 Problem response. Shared across the 4 services (not the gateway, which never routes internal paths).

No Catalog-specific application/infrastructure service exists yet.

## Runtime status and update log

- 2026-12-02 — Skeleton created (roadmap phase 2): project structure, composition root, health/readiness, configuration shape, Dockerfile. No FR/NFR implemented yet; this slice only establishes NFR-20 (layering), NFR-22 (image build), and part of NFR-23 (`/health`, `/ready` exist; correlation propagation exists but has nothing business-specific to correlate yet).
- 2026-12-02 — Phase 3: wired the shared service-credential validation middleware ahead of any internal endpoint existing. Partially addresses the service-credential requirement in [04-shared-contracts-and-messaging.md](../implementation/04-shared-contracts-and-messaging.md); has no effect yet since no `/api/internal/*` route exists.
- Known gaps: no persistence, no authentication, no caching, no notification outbox, no internal REST client usage (the shared `AddInternalRestClient<T>` helper exists in `BuildingBlocks.Observability` but Catalog has nothing to call yet), no business endpoint. All deferred to roadmap phase 4.
- Deferred verification: automated testing remains out of scope for this project phase per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md).
