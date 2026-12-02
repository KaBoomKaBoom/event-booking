# Event Booking & Ticketing Platform

## Purpose

You are implementing the Event Booking & Ticketing Platform described by the implementation specification in `docs/implementation/`. Treat that documentation as the working contract derived from `ArchitectureDocument.md`.

Before changing code, read:

1. `docs/implementation/README.md`
2. `docs/implementation/00-project-overview.md`
3. `docs/implementation/02-system-architecture.md`
4. `docs/implementation/03-solution-structure-and-conventions.md`
5. The service/component specification for the requested change
6. `docs/implementation/04-shared-contracts-and-messaging.md` for any cross-service REST or notification-queue change
7. `docs/implementation/16-open-questions-and-assumptions.md` for unresolved decisions
8. `docs/implementation/18-component-documentation-standard.md` before creating or changing any component

Do not begin runtime implementation until the documentation and the relevant high-priority decisions are understood.

## Source-of-truth rules

- `ArchitectureDocument.md` is the source of confirmed requirements and architectural decisions.
- `docs/implementation/` is the implementation-level interpretation of that source.
- Preserve every requirement from `FR-01` through `FR-31` and `NFR-01` through `NFR-25`.
- Preserve the four business services, API Gateway, React frontend, database-per-service rule, internal REST communication, notification-only RabbitMQ queue, Booking-orchestrated saga, notification outbox reliability, Redis cache-aside, and hexagonal architecture.
- Do not silently resolve contradictions or missing contracts.
- Current approved project decisions supersede the earlier source wording where explicitly stated: authentication is cookie-only, and automated testing is out of scope for this phase.
- Label information as `Source requirement`, `Derived requirement`, `Proposed decision`, or `Open question` when the distinction matters.
- When implementation requires an unresolved decision, use the documented default only if it is clearly marked as a proposal; otherwise stop and ask for confirmation.
- Do not add services, databases, frameworks, infrastructure, or architecture patterns without documenting and approving the change.
- Every microservice, the API Gateway, the frontend, and Docker/Compose containerization must have a living Markdown document under `docs/components/`. Update the affected document in the same change set immediately after implementing or changing that component.
- A component document must include entity definitions, complete public/internal REST endpoint contracts with request/success/error schemas, important services/collaborators, configuration, operational behavior, requirement coverage, and deferred verification status. A route list or a link to a design plan alone is not sufficient.

## Architecture invariants

### Components

1. Catalog & Identity Service
2. Booking Service
3. Payment Service
4. Notification & Reporting Service
5. API Gateway using YARP
6. React/TypeScript/Vite frontend served by nginx

Each business service owns one private PostgreSQL database. No service may read another service's database, schema, tables, migrations, or EF entities. Cross-service business data travels through protected internal REST/JSON endpoints; only notification messages use RabbitMQ.

### Technology baseline

- Backend: current .NET LTS, ASP.NET Core Web API, C#
- Persistence: PostgreSQL, Entity Framework Core, Npgsql
- Cache: Redis with StackExchange.Redis and cache-aside
- Messaging: RabbitMQ durable notification queue; Catalog and Booking publish, Notification & Reporting is the sole consumer
- Gateway: YARP
- Resilience: Polly
- Frontend: React, TypeScript, Vite, nginx
- Verification: manual implementation review only for this project phase; automated testing is out of scope
- Deployment: Docker and Docker Compose

Do not introduce Kubernetes or real external payment/messaging providers. Payment, email, SMS, and push providers remain simulated. Never process or store real card data.

### Internal service structure

Use the following dependency direction:

`API/Presentation -> Application -> Domain`

`Infrastructure -> Application/Domain ports`

- `Domain`: aggregates, entities, value objects, invariants, domain behavior, domain exceptions, and domain-level abstractions. No framework or infrastructure references.
- `Application`: commands, queries, use cases, orchestration, ports, validation, idempotency, and application contracts.
- `Infrastructure`: EF Core, PostgreSQL, Redis, internal REST clients, RabbitMQ notification adapters, notification outbox/consumer workers, provider adapters, and external integrations.
- `API/Presentation`: controllers, HTTP DTOs, middleware, authentication, problem responses, and HTTP-specific concerns.
- `Composition root`: configuration and dependency registration.

Use separate request/response models, integration-event contracts, and persistence entities. Never expose EF entities through HTTP or use shared persistence models as messaging contracts.

## Business ownership

- **Catalog & Identity** owns users, roles, credentials, organizer status, profiles/preferences, events, festivals, ticket definitions, opaque cookie sessions/refresh records, and notification outbox. It serves internal REST event data and publishes `UserRegistered` and `EventCancelled` notification messages.
- **Booking** owns authoritative inventory, general admission and numbered seats, reservations, bookings, tickets, lifecycle state, saga state, and notification outbox. It calls Catalog and Payment through internal REST and publishes `TicketIssued`, `BookingCancelled`, `PaymentFailed`, and `RefundCompleted` notification messages.
- **Payment** owns quotes, price breakdowns, promo codes/usages, payment attempts, refunds, receipts, and provider adapters. It exposes internal REST endpoints and does not use RabbitMQ.
- **Notification & Reporting** owns notification preferences/contact copies, delivery logs, reminder claims, sales/attendance reports, exports, and processed notification message IDs. It is the sole RabbitMQ consumer and calls other services through internal REST.
- **Gateway** is stateless: routing, cookie authentication validation, coarse route policies, rate limiting, correlation IDs, and Swagger aggregation. It owns no business data and never routes internal service endpoints.
- **Frontend** calls only the Gateway and is never an authorization boundary.

## Mandatory business invariants

- Money uses `decimal(18,2)` and an explicit currency code.
- The opaque session cookie expires after 15 minutes; the opaque refresh cookie expires after seven days.
- Gateway rate limit is 100 requests per minute per IP.
- Account lockout occurs after five failed logins in 15 minutes.
- Reservation hold is 10 minutes by default; test TTL may be one minute.
- Maximum is six tickets per user per event by default.
- Booking inventory is strongly consistent. Under concurrency, zero overselling and zero duplicate seat assignment are permitted.
- A booking can be `Reserved`, `Paid`, `Issued`, `Used`, `Expired`, `Cancelled`, or `Refunded`; invalid transitions must be rejected.
- A QR code is unique and a ticket scan succeeds only once.
- Notification failure must not block booking completion.
- Email is mandatory; SMS and push are simulated optional channels.
- The frontend booking flow must be completable in at most five steps and usable at 360px width.

## Communication and consistency rules

Inter-service business calls use REST/JSON over protected internal `/api/internal/*` endpoints. The gateway does not route these endpoints. Use `HttpClientFactory`, service-to-service credentials, OpenAPI DTOs, correlation IDs, and idempotency keys for retryable commands. Apply Polly to every remote REST call: 1-second timeout, at most 2 retries with backoff for idempotent calls, circuit breaker after 5 consecutive failures, clear error within 5 seconds when a dependency is down, and failure within 200ms once the circuit is open.

RabbitMQ is used only for notification messages. Delivery is at-least-once, never exactly-once. Catalog and Booking are producers; Notification & Reporting is the only consumer. Payment never consumes or publishes RabbitMQ messages.

Every notification message must use the versioned notification envelope with `messageId`, `messageType`, `version`, `occurredAt`, `producer`, `correlationId`, `idempotencyKey`, and `payload`.

Catalog and Booking state changes plus their notification outbox rows commit in the same local transaction. Notification publishers use durable messages and publisher confirms. Notification persists a processed-message/deduplication record with a unique message identifier and acknowledges only after the local delivery/projection effect commits. Duplicate delivery must be harmless. Retry transient notification failures with bounded backoff and dead-letter exhausted messages. Preserve notification messages through broker outages and support replay.

Every request, internal REST call, and notification message carries a correlation ID. Propagate it through HTTP, messages, logs, retries, and saga steps.

## Booking saga rules

Booking is the saga orchestrator:

1. Validate published event, availability, active user, per-user limit, and promo code.
2. Reserve inventory atomically inside Booking.
3. Persist a `Reserved` booking and expiry.
4. Obtain the Payment quote through protected REST with the documented Polly policy.
5. Call Payment pay through REST with an idempotency key.
6. Handle the idempotent REST payment result.
7. On success, transition to `Paid`, issue unique QR tickets, and enqueue `TicketIssued` notification.
8. On payment failure or expiry, release inventory and enqueue the resulting notification message.
9. On cancellation, call the configured refund through the original payment method and enqueue notification after the REST result.

Use a transaction, row locks or optimistic concurrency, unique constraints, and bounded retries. Never use distributed transactions or a distributed lock as a substitute for Booking's local inventory boundary.

## Security rules

- Hash passwords with PBKDF2 or BCrypt using at least 100,000 iterations or an equivalent slow salted algorithm.
- Use opaque secure HttpOnly cookies only: a 15-minute session cookie and seven-day refresh cookie. Store hashes server-side and apply CSRF protection to cookie-authenticated state-changing requests. Do not create JWTs or bearer tokens.
- Validate all input server-side and use parameterized EF Core queries.
- Gateway authentication does not replace service-level authorization. Services recheck role, ownership, account status, and business state.
- Return 401 for missing/invalid authentication, 403 for wrong role/ownership, 404 for missing resources, 409 for state/idempotency/concurrency conflicts, 429 for rate limiting, and 503 for unavailable dependencies.
- Never log passwords, tokens, card data, secrets, or raw provider credentials.
- Keep secrets in environment/configuration injection, never source control.
- CORS, CSRF, cookie attributes, token revocation, and refresh-token reuse detection must follow the security specification and documented decisions.

## Required design patterns

Implement these as real runtime behavior, not marker classes:

- Catalog & Identity: Builder, Prototype, Proxy, Composite
- Booking: State, Command, Chain of Responsibility, Facade
- Payment: Abstract Factory, Adapter, Strategy, Decorator
- Notification & Reporting: Factory Method, Observer, Template Method

Use `docs/implementation/17-design-patterns.md` for participants, collaboration, DI, failure cases, and manual behavioral proof. Automated pattern tests are out of scope for this project phase.

## API and frontend rules

Preserve all source routes documented in `06-api-gateway-specification.md` and the service specifications. For contracts absent from the source, use explicit proposed schemas and do not present them as approved decisions.

The frontend must:

- Keep authentication entirely in secure HttpOnly session/refresh cookies; never expose authentication values to JavaScript.
- Use a typed API client and correlation IDs.
- Handle loading, empty, validation, success, error, and expiry states.
- Display reservation countdown based on server expiry, not client authority.
- Provide accessible QR/ticket fallback content.
- Treat client-side roles as presentation only.
- Meet Lighthouse performance >=80, accessibility >=85, and 360px usability targets.

## Quality gates

Before declaring a change complete:

1. Read the relevant implementation documents and identify affected FR/NFR IDs.
2. Check ownership and dependency direction; no cross-service database or implementation reference.
3. Add migrations for schema changes; never require manual database steps.
4. Document REST and notification-message contracts for changed behavior.
5. Verify correlation IDs, structured/redacted logs, health/readiness, retries, idempotency, and failure behavior by inspection where relevant.
6. Do not create test projects or run automated test suites in this project phase.
7. Update traceability or the relevant specification when behavior or a decision changes.
8. Report any unverified target or unresolved question instead of claiming completion.

Required quantitative gates include:

- Catalog list/detail p95 <=300ms warm-cache and search/filter p95 <=500ms.
- Reservation p95 <=800ms including Catalog and Payment REST calls, excluding simulated provider time.
- Redis hit ratio >=80% and cached median >=3x faster.
- 200 parallel requests against 50 units produce exactly 50 successes and zero oversell.
- Expired test reservations release within 30 seconds after TTL.
- Payment failure releases inventory within 2 seconds and notification delivery is p95 <=5 seconds.
- Duplicate notification-message replay ten times produces exactly one effect; repeated payment commands with one idempotency key charge exactly once.
- Notification outage does not block bookings; queued messages drain within 60 seconds.
- Internal REST calls use a 1-second timeout, two retries for idempotent calls, and breaker after five failures; dependency failure is clear within 5 seconds and open-circuit failure within 200ms.
- Protected endpoints return correct 401/403 behavior.
- Automated coverage and unit-suite targets are deferred; do not claim them as met. Keep zero compiler warnings as an implementation goal.
- Compose reaches healthy state within three minutes; service images remain below 300MB.

## Development workflow

### Before editing

- Inspect the current repository and existing changes.
- Read the relevant specification files.
- State the smallest implementation slice and its acceptance check.
- Check `16-open-questions-and-assumptions.md` before making a decision that is not source-defined.
- Check the relevant `docs/components/*.md` file and plan its update in the same implementation slice. Create it if the component is being implemented for the first time.

### While editing

- Keep changes focused and preserve existing user changes.
- Prefer existing repository conventions over new abstractions.
- Keep controllers thin and domain/application code infrastructure-independent.
- Do not claim deferred testing targets are met or weaken source requirements without recording the scope decision.
- Do not commit secrets, generated credentials, real provider integrations, or manual schema scripts.
- Keep component documentation synchronized with the implementation; include all changed entities, endpoint success/error cases, important services, and configuration immediately after the code change.

### After editing

- Run the narrowest executable validation immediately.
- Repair failures in the same slice before widening scope.
- Run the relevant build, static inspection, frontend typecheck if available, and Compose checks; do not add or run automated test projects.
- Review the diff for accidental architecture changes.
- Review the affected component document for completeness and consistency with the code.
- Summarize changed files, component documentation updates, manual verification performed, requirement coverage, deferred verification, and remaining risks.

## Roadmap

Follow `docs/implementation/15-implementation-roadmap.md`. The preferred first implementation slice is:

1. Repository and Compose skeleton.
2. Internal REST contracts/clients, correlation, notification outbox/processed-message ports, health/readiness, and test fixtures.
3. Catalog registration/login and one published seeded general-admission event.
4. Booking reservation with atomic inventory and expiry.
5. Payment quote/pay REST plus one simulated provider.
6. Successful payment response, QR ticket issuance, notification queue delivery, and attendee ticket view.
7. Payment failure compensation, REST idempotency, and notification restart behavior reviewed manually.

Implement optional seating, festivals, admin statistics, SMS/push, and richer reporting only after the Must vertical slice and its concurrency/reliability behavior has been reviewed.

## Completion definition

A task is complete only when the implementation, migrations/contracts, observability, security behavior, and component documentation are consistent with the affected requirements. Do not claim deferred testing targets as complete, and do not claim the platform or a phase is complete while a required measurable target, migration, contract, component document, or high-priority decision remains unresolved.
