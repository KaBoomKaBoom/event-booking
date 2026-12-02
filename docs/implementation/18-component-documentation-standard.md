# Component Documentation Standard

## Purpose

Every implemented component must have a living Markdown document that explains the implementation as it exists in the repository. These documents are part of the coding-agent contract and must be updated immediately after implementing or changing the related component. Do not defer documentation to the end of a phase.

## Required documents

Create and maintain these documents as implementation begins:

| Component | Required document |
|---|---|
| Catalog & Identity microservice | `docs/components/catalog-identity-service.md` |
| Booking microservice | `docs/components/booking-service.md` |
| Payment microservice | `docs/components/payment-service.md` |
| Notification & Reporting microservice | `docs/components/notification-reporting-service.md` |
| API Gateway | `docs/components/api-gateway.md` |
| React frontend | `docs/components/frontend.md` |
| Docker and Compose containerization | `docs/components/containerization.md` |

The documents directory may be created with the first implementation slice. A component document must exist before declaring that component implemented. The detailed design documents in `docs/implementation/` define the intended behavior; component documents record the implemented behavior, actual paths, actual configuration, and known deviations.

## Update rule

After every implementation change, update the affected component document in the same change set. This applies to new features, endpoint changes, entity/schema changes, configuration changes, message changes, UI workflows, Docker changes, and removed behavior.

Each update must:

1. Describe what changed and why.
2. Record the current implementation rather than a planned design.
3. Identify affected FR/NFR IDs or explicitly state that no requirement changed.
4. Record proposed decisions, deviations, limitations, and unresolved questions.
5. Update examples and error cases when a contract changes.

Do not claim a feature is documented when the document only links to a plan and omits the implemented details.

## Required content

Every component document must contain the following sections where applicable.

### 1. Component overview and architecture

- Purpose, responsibilities, and explicit non-responsibilities.
- Deployment boundary and runtime entry point.
- Project/folder structure and important classes/modules.
- Hexagonal layer responsibilities and dependency direction.
- Dependencies on other components and permitted communication paths.
- Database ownership and data-isolation rules.
- Configuration and environment variables, excluding secret values.
- Authentication, authorization, correlation, and error-handling behavior.

### 2. Entity definitions

Document every persistent or business entity owned by the component:

- Entity name and business responsibility.
- Fields, types, nullability, defaults, and value-object meanings.
- Primary keys, local foreign keys, indexes, unique constraints, and concurrency tokens.
- Relationships and deletion behavior.
- State/lifecycle transitions and invariants.
- Sensitive-data handling and retention.
- EF Core table/migration mapping where applicable.
- Example JSON only for entities exposed through an approved API; never expose persistence entities directly.

For frontend entities, document TypeScript models, API DTOs, client state, and server-authoritative fields. For containerization, document service/container definitions, volumes, networks, health checks, dependency conditions, and configuration objects instead of database entities.

### 3. API endpoint reference

Document every public and internal REST endpoint owned or called by the component. Each endpoint entry must include:

- HTTP method and complete path.
- Public or internal classification.
- Purpose and owning component.
- Authentication, cookie requirements, service credential, role, ownership, and CSRF requirements.
- Path parameters, query parameters, headers, and idempotency/correlation requirements.
- Complete request body schema, field rules, and a valid example.
- Success status code(s), response headers, response schema, and example response.
- Every expected error case with status code, stable error code, and response format, including validation, authentication, authorization, not-found, conflict, dependency, timeout, and rate-limit cases where applicable.
- Transactional and persistence side effects.
- REST calls, notification messages, cache effects, or UI state changes caused by the endpoint.
- Retry and idempotency behavior.
- Pagination, filtering, sorting, date/time, money, and currency rules where applicable.

A route table without schemas and error responses is incomplete.

### 4. Important services and runtime collaborators

Document important application and infrastructure services:

- Service/class name and responsibility.
- Interface/port and implementation.
- Lifetime and dependency-injection registration.
- Inputs, outputs, side effects, and transaction boundaries.
- Failure behavior, timeout/retry/circuit policy, and idempotency.
- Correlation/logging behavior.
- Related design pattern, if one is required by the architecture.

Include controllers, application use cases, domain services, repositories, REST clients, notification outbox/publisher/consumer workers, cache services, provider adapters, schedulers, and frontend API/state services when they are relevant to the component.

### 5. Runtime operations and verification status

Record:

- Startup, migration, readiness, health, and shutdown behavior.
- Logging and metrics that are actually implemented.
- Manual verification performed.
- Deferred verification because automated testing is out of scope.
- Known gaps, risks, and follow-up decisions.
- Last implementation update date and affected requirement IDs.

Never include secrets, passwords, cookie values, service credentials, or real payment data in documentation.

## Component-specific minimums

### Microservices

The Catalog, Booking, Payment, and Notification & Reporting documents must include owned entities, migrations, public/internal REST endpoints, REST clients, notification queue behavior where applicable, important services, configuration, authorization, and transaction/idempotency boundaries.

### Frontend

The frontend document must include routes/pages, role-specific workflows, TypeScript API models, cookie session behavior, API client calls, loading/empty/error/success/expiry states, accessibility behavior, responsive constraints, and server-authoritative countdown/ticket data.

### Gateway

The Gateway document must include YARP route mappings, public versus internal route isolation, cookie authentication validation, rate limiting, correlation propagation, upstream timeout/error mapping, health endpoints, and destination configuration.

### Containerization

The containerization document must include every Compose service, image/build context, ports, networks, volumes, environment variables by purpose, health checks, startup dependencies, migration behavior, restart policy, resource expectations, and clean-start procedure. Never record actual secret values.

## Completion rule

A component is not complete when its code merely compiles. It is complete only when its component document describes the implemented entities, endpoint contracts and all expected responses, important services, operational behavior, requirement coverage, and known deferred verification. Review the document whenever code and documentation disagree; implementation and the current component document must be corrected together.
