# Event Booking & Ticketing Platform Implementation Specification

This directory is the implementation contract derived from `ArchitectureDocument.md`. It is written for a coding agent: implement confirmed source requirements exactly, use proposed decisions where marked, and resolve open questions before treating them as approved architecture.

## Reading order

1. [Project overview](00-project-overview.md)
2. [Requirements traceability](01-requirements-traceability.md)
3. [System architecture](02-system-architecture.md)
4. [Solution structure and conventions](03-solution-structure-and-conventions.md)
5. [Shared contracts and messaging](04-shared-contracts-and-messaging.md)
6. [Frontend](05-frontend-specification.md) and [API Gateway](06-api-gateway-specification.md)
7. Service specifications: [Catalog & Identity](07-catalog-identity-service.md), [Booking](08-booking-service.md), [Payment](09-payment-service.md), [Notification & Reporting](10-notification-reporting-service.md)
8. [Design-pattern catalogue](17-design-patterns.md)
9. [Security](11-security-specification.md), [testing scope](12-testing-and-quality.md), [deployment](13-docker-and-deployment.md), and [observability](14-observability-and-resilience.md)
10. [Roadmap](15-implementation-roadmap.md) and [open questions](16-open-questions-and-assumptions.md)
11. [Component documentation standard](18-component-documentation-standard.md)

Living component documents are maintained under [`docs/components/`](../components/): [Catalog & Identity](../components/catalog-identity-service.md), [Booking](../components/booking-service.md), [Payment](../components/payment-service.md), [Notification & Reporting](../components/notification-reporting-service.md), [API Gateway](../components/api-gateway.md), [frontend](../components/frontend.md), and [containerization](../components/containerization.md).

## Agent rules

- Do not add a service, database, framework, direct service reference, or architecture pattern without recording and approving a proposed decision.
- Treat `Source requirement` statements as binding. `Derived requirement` statements are necessary consequences. `Proposed decision` statements are defaults pending confirmation. `Open question` statements must not be silently resolved.
- Keep each service's database private. Exchange business data through protected internal REST/JSON ports; use RabbitMQ only for notification messages.
- Use Polly on every remote REST call, idempotency keys for retryable commands, and a transactional notification outbox. Notification delivery is at-least-once with processed-message deduplication; never assume exactly-once delivery.
- Preserve the source quantitative targets. A test is not complete until its measurement method and reference environment are recorded.
- Every microservice, the API Gateway, the frontend, and Docker/Compose containerization must have a living Markdown component document. Update the affected document in the same change set immediately after implementing or changing that component.
- Each component document must include entity definitions, complete public/internal REST endpoint contracts with request/success/error schemas, important services and collaborators, configuration, operational behavior, requirement coverage, and deferred verification status. See [component documentation standard](18-component-documentation-standard.md).

## Completion checklist

| Area | Status |
|---|---|
| All required files created | Complete |
| FR-01 through FR-31 traced | Complete |
| NFR-01 through NFR-25 traced | Complete |
| All 15 GoF patterns assigned and specified | Complete |
| Source routes and notification messages catalogued | Complete |
| Database ownership and service boundaries | Complete |
| Booking saga and compensation | Complete |
| Security, deployment, observability | Complete |
| Open questions and proposed defaults | Complete |
| Component documentation requirement defined | Complete |
| Component documentation files created | Complete |
| Component documents updated with each implementation change | Required during implementation |
| Markdown link and identifier checks | Complete |
| Runtime implementation | Not started; outside this documentation task |

## Validation categories

The final documentation validation must confirm: identifiers, routes, notification messages, patterns, ownership boundaries, saga consistency, concurrency guarantees, quantitative targets, cross-document links, roadmap dependencies, and absence of undocumented architecture changes. Automated testing is explicitly deferred; see [testing scope](12-testing-and-quality.md).
