# Implementation Roadmap

## Phases

| Phase | Objective and completion criteria | Requirements/verification status |
|---|---|---|
| 1. Validate docs | Confirm proposed decisions, routes, REST contracts, measurements and ownership. | Traceability and open-question review; automated testing deferred. |
| 2. Skeleton | Create solution, projects, Compose, migrations, health/readiness and the initial `docs/components/` document set. | NFR-20/22/23/24 documented; no test projects. |
| 3. Foundations | Internal REST contracts/clients, service credentials, correlation, Polly policies, notification outbox/RabbitMQ topology, Redis adapter. | NFR-10, NFR-13; manual contract review. |
| 4. Catalog/Identity | Auth, cookie sessions, roles, events, ticket types, cache, REST availability and four patterns; update the Catalog component document immediately. | FR-01..12; manual implementation review. |
| 5. Booking inventory | Inventory, GA/seats, validation chain, reservation TTL, lifecycle and four patterns; update the Booking component document immediately. | FR-13..19; concurrency behavior documented, not executed. |
| 6. Payment/pricing | Quote, modifiers/promos, two simulated providers, payment/refund/receipt and four patterns; update the Payment component document immediately. | FR-20..25; idempotency behavior reviewed, not tested. |
| 7. Saga integration | Connect synchronous quote/pay/refund REST calls, compensation, ticket issue/QR, notification outbox. | FR-23/24; manual success/failure flow review. |
| 8. Notifications/reports | Notification queue consumer, preferences/channels, reminders, REST-collected reports, CSV/PDF and three patterns; update the Notification component document immediately. | FR-26..30; manual queue/report review. |
| 9. Gateway/frontend | YARP routes/cookie policies, typed client, roles, five-step booking, QR, reports, nginx; update Gateway and frontend component documents immediately. | FR-31, NFR-14/16/25; scores not measured. |
| 10. Hardening | Security, rate limits, lockout, redaction, resilience, migrations and policy review. | NFR-13..17/23; automated scans deferred. |
| 11. Verification | No implementation work in current scope; retain deferred scenarios in [testing scope](12-testing-and-quality.md). | Automated verification deferred. |
| 12. Release docs | Record decisions, known gaps, clean startup procedure, and verify every required component document is current. | README checklist must show testing deferred and component documentation complete. |

## Minimal vertical slice

Implement one seeded published general-admission event, attendee registration/login, 1-2 ticket types, reservation, internal REST quote/pay, one simulated provider, successful payment response, QR issuance, notification queue delivery, and attendee ticket view. Then add failure compensation and expiry before optional seating, festivals, admin statistics, SMS/push and richer reports.

## Definition of done for every phase

Code compiles with zero warnings; database changes have migrations; REST and notification-message contracts have documented examples; logs/correlation/health exist; authorization is server-side; no cross-service database access; implementation status is recorded against the relevant FR/NFR; automated testing remains explicitly deferred; and new architecture decisions are added to [open questions](16-open-questions-and-assumptions.md) before implementation.
