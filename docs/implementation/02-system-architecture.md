# System Architecture

## Context and boundaries

```mermaid
flowchart LR
  UI[React + Vite + nginx] --> G[YARP API Gateway]
  G --> C[Catalog & Identity]
  G --> B[Booking]
  G --> P[Payment]
  G --> N[Notification & Reporting]
  C --- CD[(catalog_db)]
  B --- BD[(booking_db)]
  P --- PD[(payment_db)]
  N --- ND[(notification_db)]
  C <--> R[(Redis)]
  C -->|notification messages| MQ{RabbitMQ durable queue}
  B -->|notification messages| MQ
  MQ --> N
  C -->|internal REST| B
  B -->|internal REST| C
  B -->|internal REST| P
  N -->|internal REST reporting/reminders| C
  N -->|internal REST reporting/reminders| B
  N -->|internal REST reporting| P
```

Services are private on the Docker network; only the gateway/frontend boundary is public. The gateway is stateless and owns no business data. Each service owns its database and migrations. Services collaborate through internal REST/JSON endpoints. RabbitMQ is used only for notification messages from Catalog and Booking to the single Notification & Reporting consumer; the booking and payment flows never wait for the notification queue.

## Dependency rules

The dependency direction inside every service is `API -> Application -> Domain`, with Infrastructure implementing Application/Domain ports. Domain has no references to ASP.NET, EF Core, RabbitMQ, Redis or provider SDKs. Application depends on abstractions, not adapters. Composition roots register adapters. No service project references another service's implementation or database.

## Responsibilities

| Component | Owns | Communication |
|---|---|---|
| Catalog & Identity | users, roles, events, festivals, ticket definitions, notification outbox | calls/receives internal REST; publishes `UserRegistered` and `EventCancelled` notification messages |
| Booking | authoritative inventory, bookings, tickets, saga, notification outbox | calls Catalog/Payment REST; publishes `TicketIssued`, `BookingCancelled`, `PaymentFailed`, `RefundCompleted` notification messages |
| Payment | quotes, promo codes/usages, payments, refunds, receipts | internal REST only; no RabbitMQ consumer |
| Notification & Reporting | notification log/preferences copy, reports, processed message IDs | sole RabbitMQ consumer; calls other services through internal REST |
| Gateway | routing, cookie authentication validation, rate limiting, correlation | no business data; never routes internal endpoints |
| Frontend | no authoritative business data | calls gateway only |

## Architectural decisions

- **Database per service:** PostgreSQL databases remain private; REST DTOs and notification message contracts are not persistence model sharing.
- **REST collaboration:** Internal REST/JSON endpoints are reachable only inside Docker, protected by a service-to-service credential, documented with OpenAPI, and called through `HttpClientFactory`.
- **Notification queue:** RabbitMQ has one durable queue consumed only by Notification & Reporting. Catalog and Booking write notification messages to local outboxes and publish them without blocking business requests.
- **Saga:** Booking orchestrates reservation, quote, payment, ticket issue and compensation through REST calls without distributed transactions.
- **Consistency:** Booking uses a transaction plus row locking or optimistic concurrency with retry. Catalog obtains availability from Booking over REST and caches it briefly; it is never authoritative for reservation.
- **Caching:** Catalog uses cache-aside and invalidates event/detail/list and short-lived availability keys on writes or refresh.
- **Resilience:** Every remote REST call uses a 1-second timeout, at most 2 retries with backoff for idempotent calls, an open circuit after five consecutive failures, and a clear error within five seconds when a dependency is down; an open circuit fails within 200ms.

## Cross-service flow

```mermaid
sequenceDiagram
  participant A as Attendee
  participant G as Gateway
  participant C as Catalog
  participant B as Booking
  participant P as Payment
  participant Q as RabbitMQ
  participant N as Notifications
  A->>G: POST /api/bookings
  G->>B: authenticated request + correlation ID
  B->>B: validate and atomically reserve
  B->>C: event/ticket validation (REST, Polly)
  B->>P: quote (1s timeout, 2 retries, Polly)
  P-->>B: quote (REST)
  B->>P: pay (REST + idempotency key)
  P-->>B: payment result (REST)
  alt success
    B->>B: Paid -> Issued; create QR tickets
    B->>Q: TicketIssued notification (outbox)
  else failure/expiry
    B->>B: release inventory; mark failed/expired
    B->>Q: PaymentFailed/BookingCancelled notification (outbox)
  end
  C->>Q: UserRegistered/EventCancelled notification (outbox)
  Q->>N: notification message
  N->>C: event/user data (REST)
  N->>B: report/reminder data (REST)
  N->>P: payment report data (REST)
```

The exact ordering of quote and payment initiation is a proposed default and is detailed in [open questions](16-open-questions-and-assumptions.md).
