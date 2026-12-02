# Notification & Reporting Service

> **Status:** Repository skeleton only (roadmap phase 2). No business logic, entities, migrations, or endpoints exist yet. Update this document in the same change set as every Notification & Reporting implementation change.

## Authoritative specification

See [Notification & Reporting implementation specification](../implementation/10-notification-reporting-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md).

## Architecture and ownership

Created project structure under `src/Services/NotificationReporting/` with the same layering as the other services: `Domain` (no references), `Application` (references `Domain`), `Infrastructure` (references `Domain`/`Application`/`BuildingBlocks.Contracts`/`BuildingBlocks.Observability`), `Api` (composition root).

`Program.cs` registers controllers (none defined yet), `AddServiceObservability()`/`UseServiceObservability()`, `AddInternalServiceCredentials()`/`UseServiceCredentialValidation()` (rejects unauthenticated `/api/internal/*` requests, though no such route exists on this service yet to protect), and maps `/health`/`/ready`. No EF Core `DbContext`, no RabbitMQ consumer, no simulated email/SMS/push providers, no Catalog/Booking/Payment internal-REST clients, no report exporters are wired yet (roadmap phase 8).

`appsettings.json` placeholder keys: `ConnectionStrings:NotificationDb`, `RabbitMq:HostName`/`QueueName`, `ServiceCredentials:Inbound`/`CatalogBaseUrl`/`BookingBaseUrl`/`PaymentBaseUrl`, `Reminders:HoursBeforeEvent` (24).

`Dockerfile`: multi-stage, `mcr.microsoft.com/dotnet/sdk:10.0` build / `mcr.microsoft.com/dotnet/aspnet:10.0` runtime with `curl`, non-root `appuser`, context is the repository root.

## Entity definitions

None implemented yet. Planned entities (`NotificationPreferences`, `NotificationDeliveries`, `ReminderClaims`, `SalesProjection`, `AttendanceProjection`, `ProcessedNotificationMessages`) are specified in [10-notification-reporting-service.md](../implementation/10-notification-reporting-service.md); no EF Core types or migrations exist.

## API endpoint reference

| Method/path | Classification | Behavior |
|---|---|---|
| `GET /health` | operational | Liveness only. |
| `GET /ready` | operational | Currently equivalent to healthy; no readiness-tagged checks registered yet (RabbitMQ consumer readiness is phase 8 work). |

No business endpoint (`/api/notifications/preferences`, `/api/reports/sales`, `/api/reports/attendance`) exists yet, and no queue consumer is registered.

## Important services

Only the shared `BuildingBlocks.Observability` wiring is present. The RabbitMQ consumer, processed-message deduplication, Factory Method/Observer/Template Method pattern code, reminder scheduler, and report exporters are not implemented.

## Runtime status and update log

- 2026-12-02 — Skeleton created (roadmap phase 2). No FR/NFR implemented yet.
- 2026-12-02 — Phase 3: wired the shared service-credential validation middleware ahead of any internal endpoint existing.
- Known gaps: everything in "Important services" above.
- Deferred verification: automated testing remains out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md). Duplicate-delivery and restart-drain scenarios cannot be exercised until the consumer exists.
