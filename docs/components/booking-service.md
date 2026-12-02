# Booking Service

> **Status:** Repository skeleton only (roadmap phase 2). No business logic, entities, migrations, or endpoints exist yet. Update this document in the same change set as every Booking implementation change.

## Authoritative specification

See [Booking implementation specification](../implementation/08-booking-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md).

## Architecture and ownership

Created project structure under `src/Services/Booking/` with the same layering as Catalog & Identity: `Domain` (no references), `Application` (references `Domain`), `Infrastructure` (references `Domain`/`Application`/`BuildingBlocks.Contracts`/`BuildingBlocks.Observability`), `Api` (references all three plus `BuildingBlocks.Observability`, hosts the composition root).

`Program.cs` registers controllers (none defined yet), `AddServiceObservability()`/`UseServiceObservability()`, `AddInternalServiceCredentials()`/`UseServiceCredentialValidation()` (rejects unauthenticated `/api/internal/*` requests, though no such route exists on Booking yet to protect), and maps `/health`/`/ready`. No EF Core `DbContext`, no Catalog/Payment internal-REST clients, no reservation-expiry worker, no notification outbox are wired yet (roadmap phase 5/7).

`appsettings.json` placeholder keys: `ConnectionStrings:BookingDb`, `RabbitMq:HostName`/`QueueName`, `Reservation:DefaultHoldMinutes` (10)/`MaxTicketsPerUserPerEvent` (6), `ServiceCredentials:Inbound`/`CatalogBaseUrl`/`PaymentBaseUrl`, `Resilience:TimeoutSeconds` (1)/`RetryCount` (2)/`CircuitBreakerFailureThreshold` (5) — values only, Polly policies are not implemented yet.

`Dockerfile`: multi-stage, `mcr.microsoft.com/dotnet/sdk:10.0` build / `mcr.microsoft.com/dotnet/aspnet:10.0` runtime with `curl`, non-root `appuser`, context is the repository root.

## Entity definitions

None implemented yet. Planned entities (`InventoryUnits`/`InventoryBuckets`, `Bookings`, `BookingItems`, `Tickets`, `SagaStates`, `NotificationOutbox`, REST idempotency records) are specified in [08-booking-service.md](../implementation/08-booking-service.md); no EF Core types or migrations exist.

## API endpoint reference

| Method/path | Classification | Behavior |
|---|---|---|
| `GET /health` | operational | Liveness only. |
| `GET /ready` | operational | Currently equivalent to healthy; no readiness-tagged checks registered yet. |

No business endpoint (`/api/bookings/*`, `/api/tickets/*`, internal availability/cancellation endpoints) exists yet.

## Important services

Only the shared `BuildingBlocks.Observability` wiring is present. The Booking facade, validation chain, state/command objects, inventory transaction service, Catalog/Payment REST clients, expiry worker, QR service, and notification outbox publisher are not implemented.

## Runtime status and update log

- 2026-12-02 — Skeleton created (roadmap phase 2). No FR/NFR implemented yet.
- 2026-12-02 — Phase 3: wired the shared service-credential validation middleware ahead of any internal endpoint existing.
- Known gaps: everything in "Important services" above; the State/Command/Chain of Responsibility/Facade patterns (17-design-patterns.md) have no code yet.
- Deferred verification: automated testing remains out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md). The 200-parallel-reservation concurrency scenario cannot be exercised until inventory exists.
