# Solution Structure and Conventions

## Proposed repository layout

```text
src/
  Gateway/ApiGateway/
  Services/CatalogIdentity/{Domain,Application,Infrastructure,Api}
  Services/Booking/{Domain,Application,Infrastructure,Api}
  Services/Payment/{Domain,Application,Infrastructure,Api}
  Services/NotificationReporting/{Domain,Application,Infrastructure,Api}
  Frontend/
  BuildingBlocks/Contracts/       # message DTOs only, never persistence entities
  BuildingBlocks/Observability/    # correlation/logging primitives only
 deploy/docker-compose.yml
docs/components/                  # living implementation docs per component
```

If the implementation repository chooses a different layout, it must preserve these dependency boundaries and record the mapping in this document.

## Layer responsibilities

- **Domain:** aggregates, entities, value objects, enums, invariants, domain exceptions, domain services, and ports needed by domain behavior. No framework references.
- **Application:** commands, queries, use cases, orchestration, validation chain, ports, DTOs, idempotency and transaction policies. Controllers are not placed here.
- **Infrastructure:** EF Core DbContexts/mappings/migrations, PostgreSQL/Redis/RabbitMQ notification adapter, internal REST clients, simulated providers, notification outbox/consumer workers, and external clients.
- **API:** controllers, HTTP models, authentication middleware, filters, status mapping, and health/readiness endpoints.
- **Composition root:** configuration binding, dependency injection, hosted worker registration, serializer and resilience policy registration.

## Naming and code rules

Use PascalCase for public C# types and members, camelCase for parameters/locals, explicit descriptive names, nullable reference types, async suffixes for asynchronous methods, and one public type per file where practical. Request/response contracts are separate from domain entities. Do not expose EF entities from controllers. Use UTC `DateTimeOffset` and ISO-8601 JSON. Use `decimal(18,2)` plus currency code for money.

## Persistence rules

Each service has its own Entity Framework Core `DbContext`, connection string, migration history and database. Foreign keys may only point within that database. Entity Framework Core migrations are the only schema initialization mechanism. Add unique indexes for email, QR code, provider idempotency keys and seat assignment as appropriate. Use a concurrency token/version on mutable inventory and booking rows.

## Configuration

All environment-specific values come from configuration/environment variables, never source control: database connections, Redis/RabbitMQ endpoints, cookie names and settings, session/refresh lifetimes, cookie encryption/data-protection keys, service credentials, Polly values, rate limits, pricing/refund policy, simulated-provider behavior, and export settings. Secrets must never be committed.

## Error and API conventions

Use a consistent RFC 7807-style problem response with `type`, `title`, `status`, `code`, `detail` safe for clients, `traceId`, and `correlationId`. Validation is 400, missing authentication 401, wrong role/ownership 403, missing resource 404, conflict/idempotency/state conflict 409, rate limit 429, and transient upstream failure 503. Never log passwords, tokens, card numbers, or refresh-cookie contents.

## Dependency injection

Register ports against adapters only in the composition root. Register typed internal REST clients with `HttpClientFactory` and Polly; register RabbitMQ only in Catalog/Booking notification producers and Notification's consumer. Keep Domain-to-Infrastructure and cross-service implementation references absent by construction. Automated test projects and test-package registration are out of scope for this project.
