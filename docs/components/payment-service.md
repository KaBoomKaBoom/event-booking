# Payment Service

> **Status:** Repository skeleton only (roadmap phase 2). No business logic, entities, migrations, or endpoints exist yet. Update this document in the same change set as every Payment implementation change.

## Authoritative specification

See [Payment implementation specification](../implementation/09-payment-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md).

## Architecture and ownership

Created project structure under `src/Services/Payment/` with the same layering as the other services: `Domain` (no references), `Application` (references `Domain`), `Infrastructure` (references `Domain`/`Application`/`BuildingBlocks.Contracts`/`BuildingBlocks.Observability`), `Api` (composition root).

`Program.cs` registers controllers (none defined yet), `AddServiceObservability()`/`UseServiceObservability()`, `AddInternalServiceCredentials()`/`UseServiceCredentialValidation()` (rejects unauthenticated `/api/internal/*` requests, though no such route exists on Payment yet to protect), and maps `/health`/`/ready`. No EF Core `DbContext`, no provider adapters/factories, no promo/idempotency logic are wired yet (roadmap phase 6). Payment never registers a RabbitMQ client, consistent with the architecture rule that Payment does not use the notification queue.

`appsettings.json` placeholder keys: `ConnectionStrings:PaymentDb`, `Pricing:VatRate`/`ServiceFeeRate`/`Currency` (values are 0.0/"EUR" placeholders, not approved rates), `ServiceCredentials:Inbound`, `ProviderSimulation:Mode`.

`Dockerfile`: multi-stage, `mcr.microsoft.com/dotnet/sdk:10.0` build / `mcr.microsoft.com/dotnet/aspnet:10.0` runtime with `curl`, non-root `appuser`, context is the repository root.

## Entity definitions

None implemented yet. Planned entities (`PromoCodes`, `PromoUsages`, `Payments`, `Refunds`, `Receipts`, REST idempotency records) are specified in [09-payment-service.md](../implementation/09-payment-service.md); no EF Core types or migrations exist.

## API endpoint reference

| Method/path | Classification | Behavior |
|---|---|---|
| `GET /health` | operational | Liveness only. |
| `GET /ready` | operational | Currently equivalent to healthy; no readiness-tagged checks registered yet. |

No business endpoint (`/api/internal/payments/quote`, `/api/internal/payments`, `/api/internal/payments/{id}/refund`, `/api/payments/{id}`, `/api/payment-methods`, `/api/promo-codes`) exists yet.

## Important services

Only the shared `BuildingBlocks.Observability` wiring is present. Pricing decorator/strategy services, the Abstract Factory provider families, Adapter implementations, receipt formatter, and idempotency service are not implemented.

## Runtime status and update log

- 2026-12-02 — Skeleton created (roadmap phase 2). No FR/NFR implemented yet.
- 2026-12-02 — Phase 3: wired the shared service-credential validation middleware ahead of any internal endpoint existing.
- Known gaps: everything in "Important services" above; the Abstract Factory/Adapter/Strategy/Decorator patterns (17-design-patterns.md) have no code yet.
- Deferred verification: automated testing remains out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md).
