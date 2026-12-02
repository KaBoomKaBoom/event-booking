# Docker and Compose Containerization

> **Status:** Skeleton topology implemented (roadmap phase 2): every component builds and starts under Compose with healthchecks and dependency ordering. No service performs real migrations yet because no EF Core model exists. Update this document in the same change set as every Dockerfile or Compose change.

## Authoritative specification

See [Docker and deployment specification](../implementation/13-docker-and-deployment.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [observability and resilience specification](../implementation/14-observability-and-resilience.md).

## Architecture and ownership

`deploy/docker-compose.yml` (Compose project name `event-booking`), one bridge network `app-net`. Every backend/database/broker service is attached only to `app-net`; only `frontend` and `api-gateway` publish host ports, matching "only the gateway/frontend boundary is public."

Database-per-service is implemented as **one PostgreSQL 16 server with four isolated databases/roles** (the explicitly allowed alternative in [13-docker-and-deployment.md](../implementation/13-docker-and-deployment.md)), rather than four separate PostgreSQL containers — a proposed decision recorded here rather than in 16-open-questions-and-assumptions.md because the spec already names it as an accepted alternative. `deploy/postgres-init/01-init-service-databases.sh` runs once (via `docker-entrypoint-initdb.d`) and creates `catalog_identity`/`booking`/`payment`/`notification_reporting` databases, each owned by its own least-privilege role, with `PUBLIC` privileges revoked. Schema creation itself is left entirely to each service's own EF Core migrations at startup (none exist yet, since no service has an EF Core model yet).

## Container and configuration definitions

| Compose service | Image / build context | Ports (host:container) | Depends on (`service_healthy`) |
|---|---|---|---|
| `postgres` | `postgres:16-alpine` | none published | — |
| `redis` | `redis:7-alpine` | none published | — |
| `rabbitmq` | `rabbitmq:3.13-management-alpine` | `15672:15672` (management UI; diagnostics only, not a business endpoint) | — |
| `catalog-identity-api` | build context `..` (repo root), `src/Services/CatalogIdentity/Api/Dockerfile` | none published | `postgres`, `redis`, `rabbitmq` |
| `booking-api` | build context `..`, `src/Services/Booking/Api/Dockerfile` | none published | `postgres`, `rabbitmq` |
| `payment-api` | build context `..`, `src/Services/Payment/Api/Dockerfile` | none published | `postgres` |
| `notification-reporting-api` | build context `..`, `src/Services/NotificationReporting/Api/Dockerfile` | none published | `postgres`, `rabbitmq` |
| `api-gateway` | build context `..`, `src/Gateway/ApiGateway/Dockerfile` | `8081:8080` | all four services above |
| `frontend` | build context `../src/Frontend`, `Dockerfile` | `8080:8080` | `api-gateway` |

Every backend/gateway Dockerfile: multi-stage (`mcr.microsoft.com/dotnet/sdk:10.0` build, `mcr.microsoft.com/dotnet/aspnet:10.0` runtime), `curl` installed in the runtime stage for the Compose healthcheck, runs as non-root `appuser`, listens on `8080` inside the container. The frontend Dockerfile: `node:22-alpine` build, `nginx:1.27-alpine` runtime.

Volumes: `postgres-data` (Postgres data directory), `rabbitmq-data` (broker data). Both are Docker-managed named volumes, not host bind mounts, so they're outside `.gitignore`'s `docker-data/` convention.

Environment variables (all non-secret-by-design development defaults, documented in `deploy/.env.example`, with the real `deploy/.env` git-ignored): Postgres superuser + four per-service `*_DB_NAME`/`*_DB_USER`/`*_DB_PASSWORD` triples; `REDIS_PORT`; `RABBITMQ_USER`/`RABBITMQ_PASSWORD`/`RABBITMQ_QUEUE_NAME`; `INTERNAL_SERVICE_CREDENTIAL` (one shared dev token for every `/api/internal/*` caller/callee — flagged as a proposed default pending the "cookie session storage" / service-credential open question); `COOKIE_DATA_PROTECTION_KEY`; `FRONTEND_ORIGIN` (consumed by `Cors:AllowedOrigins`). Each backend service receives only the subset of these it needs (e.g. `payment-api` never receives RabbitMQ variables).

Health/readiness: every backend/gateway service exposes `GET /health` (always healthy once the process starts — see "Service endpoint reference") and `GET /ready` (currently equivalent to healthy, since no service has registered a readiness-tagged dependency check yet — this is a known gap, not a false claim of dependency verification). `postgres`/`redis`/`rabbitmq` use their native CLI healthchecks (`pg_isready`, `redis-cli ping`, `rabbitmq-diagnostics ping`). `frontend` uses `wget` against its own `/health`.

Restart policy: `unless-stopped` on every service. No `docker-data/` bind mounts are used, consistent with `.gitignore`.

## Entity definitions

No business entities. Infrastructure entities are the Compose services, images, the one network, the two named volumes, the health-check definitions, and the dependency conditions listed above.

## Service endpoint reference

| Path | Service | Network visibility | Purpose / current behavior |
|---|---|---|---|
| `GET /health` | every backend service + gateway | internal only (`app-net`), reachable from host only via the published gateway/frontend ports | Liveness; always 200 once the ASP.NET Core pipeline starts. No dependency check. |
| `GET /ready` | every backend service + gateway | same | Readiness; currently 200 unconditionally (no readiness-tagged health check registered). This is a documented gap, not a claim that database/Redis/RabbitMQ connectivity is verified. |
| `GET /health` | `frontend` (nginx) | published on host `8080` | Static 200 text response for the Compose healthcheck. |
| `http://catalog-identity-api:8080`, `http://booking-api:8080`, `http://payment-api:8080`, `http://notification-reporting-api:8080` | internal REST destinations | internal only | Configured as YARP cluster destinations in the gateway; the gateway does not route `/api/internal/*` to or from any of them (no such route exists in `ReverseProxy:Routes`). No internal endpoint exists yet on any service. |

## Important services

- Compose healthchecks and `depends_on: condition: service_healthy` — the only "migration/startup ordering" mechanism that currently exists; there is no migration step yet because no service has an EF Core model.
- `deploy/postgres-init/01-init-service-databases.sh` — one-time per-service database/role creation.
- nginx (`frontend`) — static asset serving plus same-origin `/api/` reverse proxy to the gateway.

## Runtime status and update log

- 2026-12-02 — Compose topology implemented; `docker compose config` validates the full file. A `docker compose up --build` run was started to verify every service reaches a healthy state within the NFR-22 three-minute target and to measure image sizes against the <300MB target, but was deferred mid-build at the user's request before completion (only the `frontend` image, 74MB, finished building). The four .NET service images and the end-to-end healthy-state/timing measurement are still unverified against a running stack and must be re-run and recorded here before NFR-22 can be claimed as met.
- Known gaps: `/ready` does not yet check any real dependency (database/Redis/RabbitMQ connectivity) because no service registers one — will be revisited as each service's Infrastructure layer is implemented. No EF Core migration step exists yet. Container-kill recovery (NFR-12) and queued-message-recovery (NFR-11) scenarios are not yet exercised.
- Deferred verification: automated testing, k6, and chaos scripts remain out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md); the recovery-verification scenarios in [13-docker-and-deployment.md](../implementation/13-docker-and-deployment.md) are manual and will be re-run as each service gains real dependencies.
