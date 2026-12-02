# Docker and Deployment

## Compose topology

Compose runs frontend/nginx, gateway, four services, four PostgreSQL databases (or one PostgreSQL server with isolated per-service databases), Redis and RabbitMQ for the notification queue. Use private application network(s), named database/broker volumes, explicit environment configuration, healthchecks, restart policies and dependency conditions based on readiness, not mere process start. Kubernetes is out of scope.

Each backend uses a multi-stage .NET build: restore/build/test as appropriate, publish trimmed only if verified, and a small current-LTS runtime image. Frontend builds with Vite and serves static output from nginx. Target every service image below 300 MB.

## Startup and schema

On startup, each service waits for its own database and required REST dependencies; Catalog, Booking and Notification also wait for RabbitMQ readiness where they publish/consume notification messages. Each service applies EF Core migrations in the approved startup/migration job path, then reports `/ready`. No manual schema steps are permitted. Development seed data is deterministic and disabled or protected outside development. Database connection strings are separate and least-privilege.

## Required configuration

Provide environment variables for all connection strings, cookie names/lifetimes, cookie encryption/data-protection keys, internal REST destination URLs/service credentials, RabbitMQ notification queue, Redis, pricing/refund policies, provider simulation modes, CORS origins, rate limits, and log level. Never commit secrets. Document ports and internal destination addresses in Compose configuration.

## Recovery verification

From a clean checkout, `docker compose up --build` must reach healthy state within three minutes on the reference machine. Test database initialization, broker/Redis restart, container kill/restart healthy within 30 seconds, queued message recovery, image sizes, service isolation and frontend nginx serving. Record actual measured results rather than claiming targets from configuration alone.
