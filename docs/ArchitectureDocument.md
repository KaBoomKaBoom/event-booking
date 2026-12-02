# 1. Introduction

## 1.1 Purpose and scope

This document defines the requirements, the architecture, the components and the design patterns of the **Event Booking & Ticketing Platform**, a joint project for the Software System Architecture and Software System Programming Techniques courses. It is the reference for implementation, the class and component diagrams, the final report and the presentation.

The document answers four questions: **what** the system must do (Section 2), **how** it is structured and **why** this structure was chosen (Section 3), **which components** it consists of (Section 4), and **which design patterns** are applied in each component and why (Section 5).

## 1.2 System overview

The platform lets organizers publish events and define ticket types, and lets attendees search events, reserve tickets, pay online and receive confirmed tickets. Each ticket follows a controlled lifecycle (reserved, paid, issued, used, or cancelled/refunded). Payments are made through several interchangeable methods, prices are computed from stackable rules (VAT, early-bird discount, promo codes), and users are informed through several notification channels. Organizers receive sales and attendance reports that can be exported in several formats.

The system is built as a small set of **microservices** that cooperate through **REST APIs**. A **message queue** is used only for notifications, so that sending emails, SMS and push messages never blocks or slows down the booking and payment processes. Inside each service, the code follows a layered, hexagonal (ports and adapters) structure so that the business logic remains independent of frameworks and infrastructure.

## 1.3 Technology stack

| **Area**                    | **Technology**                                                     | **Role**                                                                                 |
|-----------------------------|--------------------------------------------------------------------|------------------------------------------------------------------------------------------|
| Backend                     | .NET (current LTS), ASP.NET Core Web API, C#                       | Implementation of all services                                                           |
| Persistence                 | Entity Framework Core with Npgsql provider; PostgreSQL             | One database per service; schema managed by EF Core migrations                           |
| Caching                     | Redis (StackExchange.Redis)                                        | Cache-aside for catalog reads, short-lived data                                          |
| Messaging                   | RabbitMQ (durable queue)                                           | Asynchronous notification messages only; the Notification service is the single consumer |
| API Gateway                 | YARP (Yet Another Reverse Proxy)                                   | Single entry point, routing, JWT validation, rate limiting                               |
| Inter-service communication | REST/JSON over HTTP, HttpClientFactory, Polly                      | Calls between services; timeouts, retries and circuit breaker                            |
| Testing                     | xUnit, Moq/NSubstitute, Testcontainers, NetArchTest, k6, OWASP ZAP | Unit, integration, architecture, load and security tests                                 |
| Deployment                  | Docker and Docker Compose                                          | Reproducible, one-command environment                                                    |
| Frontend                    | React with TypeScript (Vite), served by nginx                      | Web UI for attendees, organizers and administrators                                      |

# 2. Requirements

## 2.1 Actors

| **Actor**                    | **Description**                                                                                                                                             |
|------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Attendee                     | Registered user who browses events, reserves and buys tickets, manages bookings and receives notifications.                                                 |
| Organizer                    | Registered user who creates and manages events and ticket types, and consults sales and attendance reports.                                                 |
| Administrator                | Manages users and organizer accounts, has access to platform-wide statistics.                                                                               |
| External payment providers   | Card gateway, PayPal and bank transfer provider. They are simulated in this project but accessed through the same interfaces a real provider would require. |
| External messaging providers | Email (SMTP), SMS and push providers. Also simulated.                                                                                                       |

## 2.2 Functional requirements

Priority uses the MoSCoW scale: **Must** (required for the core system), **Should** (important, included if time allows), **Could** (optional).

### 2.2.1 Identity and access

| **ID** | **Requirement**                                                                                                             | **Priority** |
|--------|-----------------------------------------------------------------------------------------------------------------------------|--------------|
| FR-01  | A user can register with email and password. The email must be unique and the password must meet a minimum strength policy. | Must         |
| FR-02  | A user can log in and receives a short-lived access token (JWT) and a refresh token.                                        | Must         |
| FR-03  | The system supports the roles Attendee, Organizer and Administrator, and restricts each operation to the allowed roles.     | Must         |
| FR-04  | A user can edit their profile (name, phone) and notification preferences (channels).                                        | Should       |
| FR-05  | An administrator can approve organizer accounts and deactivate accounts.                                                    | Could        |

### 2.2.2 Event catalog

| **ID** | **Requirement**                                                                                                                  | **Priority** |
|--------|----------------------------------------------------------------------------------------------------------------------------------|--------------|
| FR-06  | An organizer can create, edit, publish and cancel events (title, description, venue, date and time, category, city).             | Must         |
| FR-07  | An organizer can define ticket types for an event (for example Standard, VIP, Early-bird) with price, quantity and sales period. | Must         |
| FR-08  | An organizer can choose general admission or numbered seating for an event.                                                      | Should       |
| FR-09  | An organizer can duplicate an existing event as a template for a new or recurring event.                                         | Should       |
| FR-10  | An organizer can group events into a festival (an event containing sub-events) and sell the festival as one unit.                | Should       |
| FR-11  | An attendee can browse published events with pagination, filter by category, city and date, and search by title.                 | Must         |
| FR-12  | An attendee can open an event page showing details, ticket types, prices and current availability.                               | Must         |

### 2.2.3 Booking and tickets

| **ID** | **Requirement**                                                                                                                                                                                      | **Priority** |
|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------|
| FR-13  | An attendee can reserve tickets. The reservation is held for a limited time (10 minutes by default) and released if unpaid.                                                                          | Must         |
| FR-14  | The system never sells more tickets than available and never assigns the same seat twice, including under concurrent requests.                                                                       | Must         |
| FR-15  | A booking follows the lifecycle Reserved, Paid, Issued, Used. It can also become Expired, Cancelled or Refunded. Invalid transitions are rejected.                                                   | Must         |
| FR-16  | Every reservation request is validated by a sequence of rules: event is published, tickets are available, per-user limit (default 6 tickets per event), promo code is valid, user account is active. | Must         |
| FR-17  | An attendee can cancel a booking. The refund depends on the time left before the event (configurable policy, for example full refund until 48 h before).                                             | Should       |
| FR-18  | Each issued ticket has a unique code (QR). Scanning marks it as used and a second scan is rejected.                                                                                                  | Should       |
| FR-19  | An attendee can view their bookings, tickets and their current status.                                                                                                                               | Must         |

### 2.2.4 Payment and pricing

| **ID** | **Requirement**                                                                                                                                             | **Priority** |
|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------|
| FR-20  | The system supports several payment methods: card, PayPal and bank transfer (at least two implemented, simulated providers).                                | Must         |
| FR-21  | The final price is computed from the base price and stackable rules: early-bird discount, promo code, VAT and service fee. The user sees a price breakdown. | Must         |
| FR-22  | Promo codes can be a percentage or a fixed amount, with validity period, usage limit and optional event scope.                                              | Must         |
| FR-23  | If a payment fails, the booking is marked as failed and the reserved tickets are released.                                                                  | Must         |
| FR-24  | Refunds are made through the original payment method.                                                                                                       | Must         |
| FR-25  | A receipt is generated for each payment in the format required by the payment method.                                                                       | Should       |

### 2.2.5 Notifications and reporting

| **ID** | **Requirement**                                                                                                                                                   | **Priority** |
|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------|
| FR-26  | Users are notified about booking confirmation, payment success or failure, ticket issuing, cancellation and refund, and receive a reminder 24 h before the event. | Must         |
| FR-27  | Notifications can be sent by email, SMS and push (simulated providers), according to the user preferences. Email is mandatory, the others are Should.             | Must         |
| FR-28  | An organizer can see sales reports per event and period (tickets sold per type, revenue) and an attendance report (tickets scanned versus sold).                  | Must         |
| FR-29  | Reports can be exported in at least two formats (PDF and CSV).                                                                                                    | Must         |
| FR-30  | An administrator can see platform-wide statistics.                                                                                                                | Could        |

### 2.2.6 User interface

| **ID** | **Requirement**                                                                                                                                                  | **Priority** |
|--------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------|
| FR-31  | A web application offers the attendee flows (browse, reserve, pay, view tickets), the organizer flows (manage events, view reports) and the administrator flows. | Should       |

## 2.3 Non-functional requirements

Every non-functional requirement has a measurable target and a verification method. Unless stated otherwise, measurements are made in the **reference environment**: a single machine with 4 vCPU and 8 GB RAM running all containers with Docker Compose, with a seeded dataset of 10,000 events and 100,000 bookings.

| **ID** | **Category**              | **Requirement**                          | **Measurable target**                                                                                                                                                                                                  | **Verification**                              |
|--------|---------------------------|------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------|
| NFR-01 | Performance               | Fast reading of the event catalog        | p95 latency of event list and event detail at most 300 ms with 200 concurrent users, warm cache                                                                                                                        | k6 load test, 5 min steady state              |
| NFR-02 | Performance               | Fast filtering and search                | p95 latency of filtered and text search at most 500 ms on 10,000 events                                                                                                                                                | k6 load test                                  |
| NFR-03 | Performance               | Fast reservation                         | p95 latency of reservation request at most 800 ms, including the REST calls to Catalog and to Payment (price quote; simulated provider excluded), at 20 requests/s                                                     | k6 load test                                  |
| NFR-04 | Performance               | Effective caching                        | Redis hit ratio at least 80% on catalog reads; median cached response at least 3 times faster than uncached                                                                                                            | Redis INFO stats, k6 report                   |
| NFR-05 | Scalability               | Horizontal scaling of read-heavy service | Catalog service runs with 2 or more instances without code change; throughput at least 1.6 times that of one instance                                                                                                  | docker compose --scale, k6 comparison         |
| NFR-06 | Scalability               | Concurrent user capacity                 | 500 concurrent users with error rate below 1%                                                                                                                                                                          | k6 load test                                  |
| NFR-07 | Consistency               | No overselling                           | With 200 parallel reservation requests for 50 remaining tickets, exactly 50 succeed and 0 are oversold; same for seats                                                                                                 | Automated concurrency integration test        |
| NFR-08 | Consistency               | Reservation expiry                       | Unpaid reservations are released at most 30 s after their time-to-live (TTL is set to 1 min in tests)                                                                                                                  | Integration test with timing assertions       |
| NFR-09 | Consistency               | Saga compensation                        | After a failed payment, tickets are released within 2 s and the user notification is delivered within 5 s (p95)                                                                                                        | End-to-end test with failing gateway          |
| NFR-10 | Reliability               | Safe processing and idempotency          | The same payment request repeated with one idempotency key charges exactly once; the same notification message replayed 10 times sends exactly 1 notification; no message lost when Notification is down for 5 min     | Integration tests, consumer stop/start        |
| NFR-11 | Availability              | Fault isolation                          | With the Notification service stopped, 100% of booking flows still complete; queued messages are delivered within 60 s after restart                                                                                   | Chaos test: stop container during load test   |
| NFR-12 | Availability              | Automatic recovery                       | A crashed service container restarts automatically and reports healthy within 30 s                                                                                                                                     | docker kill, health endpoint polling          |
| NFR-13 | Resilience                | Resilient REST calls between services    | Per call: timeout 1 s, 2 retries with backoff (idempotent calls only), circuit breaker opens after 5 consecutive failures; clear error within 5 s when a dependency is down and within 200 ms once the circuit is open | Integration test with stopped Payment service |
| NFR-14 | Security                  | Authentication and authorization         | 100% of protected endpoints return 401 without a valid token and 403 for a wrong role; access token lifetime 15 min, refresh token 7 days                                                                              | Automated API security tests                  |
| NFR-15 | Security                  | Credential protection                    | Passwords stored only as salted slow hashes (PBKDF2 or BCrypt, at least 100,000 iterations or equivalent); 0 secrets in the repository                                                                                 | Code review, secret-scanning tool             |
| NFR-16 | Security                  | Abuse protection                         | Gateway limit of 100 requests/min per IP (HTTP 429 above); account lockout after 5 failed logins in 15 min                                                                                                             | Automated test                                |
| NFR-17 | Security                  | Input handling                           | All inputs validated server-side; 0 string-concatenated SQL queries; 0 high-severity findings in an OWASP ZAP baseline scan                                                                                            | FluentValidation tests, ZAP scan              |
| NFR-18 | Testability               | Automated test coverage                  | At least 70% line coverage on Domain and Application layers; at least 1 unit test class per implemented design pattern                                                                                                 | Coverlet report                               |
| NFR-19 | Testability               | Fast, isolated unit tests                | Unit test suite runs in under 30 s with no database, broker or network                                                                                                                                                 | CI test run                                   |
| NFR-20 | Maintainability           | Code quality and dependency rules        | Cyclomatic complexity at most 10 per method; 0 compiler warnings; Domain layer has 0 references to Infrastructure; 0 project references between services (only REST contracts)                                         | Analyzers, NetArchTest architecture tests     |
| NFR-21 | Extensibility             | Open for extension                       | A new payment provider or notification channel needs at most 3 new classes and 1 DI registration, and 0 modifications to existing domain or application classes                                                        | Demonstrated and documented in the report     |
| NFR-22 | Deployability             | Simple reproducible deployment           | From a clean checkout, docker compose up brings all services to healthy state within 3 min (images built); each service image below 300 MB                                                                             | Timed run on the reference environment        |
| NFR-23 | Observability             | Traceability                             | Each request, REST call and queue message carries a correlation ID; 100% of log lines of a booking flow can be correlated across services; every service exposes /health and /ready                                    | Log inspection, health checks                 |
| NFR-24 | Data integrity            | Reproducible, exact data                 | Money stored as decimal(18,2) with currency code; the whole schema is created from EF Core migrations with 0 manual steps                                                                                              | Fresh-database startup test                   |
| NFR-25 | Usability (frontend only) | Efficient main flow                      | Booking flow completed in at most 5 steps; Lighthouse performance at least 80 and accessibility at least 85; usable from 360 px width                                                                                  | Lighthouse, manual test                       |

## 2.4 Assumptions and constraints

- External payment and messaging providers are simulated by local implementations. No real card data is processed or stored.

- The targets in Section 2.3 are sized for a student project on a single machine. They are meant to be verified and reported, not to represent production capacity.

- All services are deployed with Docker Compose. Orchestration with Kubernetes is out of scope.

- Authentication tokens are issued by the Catalog & Identity service and validated by the gateway and the services.

- Internal endpoints (/api/internal/\*) are used only for calls between services. The gateway does not route them and they accept only calls carrying a service-to-service credential.

# 3. Architecture

## 3.1 Overview

The system uses a **microservices architecture**. Four services are organized around business capabilities and are placed behind an API Gateway. Each service owns its data. Services collaborate through **synchronous REST calls** on internal endpoints that are reachable only inside the Docker network. The only asynchronous part is a **RabbitMQ queue dedicated to notifications**: Catalog and Booking publish notification messages and the Notification & Reporting service consumes them. In this way, slow or unavailable email, SMS and push providers cannot delay or break the main business flows. REST calls between services are protected with timeouts, retries, circuit breakers and idempotency keys.

![Component overview of the platform](architecture.png)

*Figure 1. High-level component view (UML component and sequence diagrams will be added in the report)*

## 3.2 Architectural style and principles

- **Decomposition by business capability**: Catalog & Identity, Booking, Payment, Notification & Reporting. Each service has one clear reason to change.

- **Database per service**: no service reads another service's tables. Data is shared only through REST APIs.

- **REST between services**: services call each other through internal REST endpoints (/api/internal/\*). These endpoints are not routed by the gateway, are protected by a service-to-service credential and are documented with OpenAPI contracts.

- **Queue only for notifications**: a RabbitMQ queue carries notification messages from Catalog and Booking to the Notification & Reporting service. It is the only asynchronous communication in the system, and nothing in the booking flow waits for it.

- **Hexagonal (ports and adapters) inside each service**: the Domain and Application layers define interfaces (ports), and Infrastructure provides implementations (adapters) for the database, REST clients, cache, broker and external providers.

- **Orchestrated saga** for the booking process: Booking calls Payment synchronously and applies compensating actions (release tickets, refund) when a step fails, so no distributed transaction is needed.

- **Strong consistency where required**: ticket inventory is strongly consistent inside the Booking service. Availability shown on catalog pages is requested from Booking and cached for a few seconds.

- **Resilience on every remote call**: timeouts, limited retries, circuit breakers and idempotency keys protect the system from slow or failing dependencies.

## 3.3 Motivation for the architecture

Each architectural decision is linked to the requirements it supports (Section 2.3).

| **Decision**                                     | **Why it is a good choice here**                                                                                                                                                                                                                                                                                                                           | **Supports**                   |
|--------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------|
| Microservices by business capability             | Browsing is read-heavy and bursty, while booking and payment are write-heavy and need strict correctness. Separate services can be scaled and tuned independently, and a defect in one area does not bring down the others.                                                                                                                                | NFR-05, NFR-06, NFR-11, NFR-12 |
| REST for communication between services          | The booking flow needs an immediate answer at every step (is the event valid, what is the price, did the payment succeed). Request/response fits this need, gives the user a definitive result and is simple to implement, test and debug with Swagger and standard HTTP tools. The core flow needs no extra infrastructure, which lowers effort and risk. | NFR-03, NFR-09, NFR-20, NFR-22 |
| Queue only for notifications                     | Sending messages is slow, depends on external providers and is not needed to complete a booking. Putting it behind a queue keeps booking and payment fast, lets them work while the Notification service is down, and absorbs bursts (for example when an event is cancelled and many attendees must be informed).                                         | NFR-03, NFR-11                 |
| Resilience policies and idempotency keys         | Synchronous calls create a runtime dependency between services. Timeouts, limited retries, circuit breakers and idempotency keys (a repeated payment request is charged only once) limit the effect of failures and prevent cascading problems.                                                                                                            | NFR-10, NFR-13                 |
| Database per service (PostgreSQL)                | Services can evolve their schema independently and cannot be coupled through shared tables. Using one PostgreSQL server with separate databases keeps the deployment light.                                                                                                                                                                                | NFR-20, NFR-24                 |
| Inventory inside Booking                         | Overselling is prevented with a single transactional boundary (optimistic concurrency or row locking) instead of a distributed lock. This is the simplest correct solution for the hardest consistency rule.                                                                                                                                               | NFR-07                         |
| Redis cache-aside                                | Event listing and detail pages, and the availability obtained from Booking, are read much more often than they change. Caching removes most database reads and remote calls and gives predictable latency under load.                                                                                                                                      | NFR-01, NFR-02, NFR-04         |
| API Gateway (YARP)                               | One public entry point simplifies clients and centralizes JWT validation, rate limiting and correlation IDs. Services and their internal endpoints stay private inside the Docker network.                                                                                                                                                                 | NFR-14, NFR-16, NFR-23         |
| Saga orchestrated by Booking                     | A booking spans Booking and Payment. Booking calls Payment over REST and, if the payment fails, compensates by releasing the tickets. This gives consistency without distributed transactions.                                                                                                                                                             | NFR-09                         |
| Outbox and idempotent consumer for notifications | A notification message is written to an outbox table in the same transaction as the state change and published by a background worker, so a confirmed booking never loses its notification. The consumer ignores duplicate messages.                                                                                                                       | NFR-10, NFR-11                 |
| Hexagonal structure inside services              | Business rules do not depend on EF Core, RabbitMQ, Redis or HTTP clients, so they are tested quickly without infrastructure and providers can be replaced by adapters.                                                                                                                                                                                     | NFR-18, NFR-19, NFR-20, NFR-21 |
| Docker Compose                                   | Everything starts with one command, which makes the demo and the grading reproducible on any machine.                                                                                                                                                                                                                                                      | NFR-22                         |

# 4. Components

Each component is described by its responsibility, the requirements it covers, the technology, its main interface, the data it owns and how it communicates with the other components.

## 4.1 Frontend

- **Responsibility**: Single-page web application giving users access to all platform features: browsing and searching events, booking and payment flow, ticket view, organizer event management and reports, administration.
- **Requirements**: FR-31 (consumes the functions of FR-01 to FR-30), NFR-25
- **Technology**: React with TypeScript, Vite, a typed API client, served by nginx.
- **Interface**: Calls only the API Gateway over HTTPS/REST. Stores the access token in memory and the refresh token in a secure cookie.

## 4.2 API Gateway

- **Responsibility**: Single public entry point. Routes requests to services, validates JWT tokens, applies rate limiting, adds and forwards the correlation ID, aggregates Swagger documentation.
- **Requirements**: FR-03 (enforcement), NFR-14, NFR-16, NFR-23
- **Technology**: ASP.NET Core with YARP.
- **Interface**: Routes: /api/auth/\* and /api/events/\* to Catalog, /api/bookings/\* and /api/tickets/\* to Booking, /api/payments/\* and /api/promo-codes/\* to Payment, /api/reports/\* and /api/notifications/\* to Notification & Reporting. Internal endpoints (/api/internal/\*) are not routed.
- **Data**: None (stateless).

## 4.3 Catalog & Identity Service

- **Responsibility**: Manages users, roles and authentication, and the event catalog: events, festivals, ticket type definitions, search and filtering. Serves the read-heavy traffic and therefore uses Redis.
- **Requirements**: FR-01 to FR-12, FR-04, FR-05; NFR-01, NFR-02, NFR-04, NFR-05, NFR-14, NFR-15
- **Technology**: .NET, EF Core, PostgreSQL (catalog_db), Redis, JWT, HttpClientFactory with Polly, RabbitMQ (publisher only).
- **Public interface**
  - `POST /api/auth/register`, /login, /refresh
  - `GET /api/events` (filters, search, paging), `GET /api/events/{id}`
  - `POST /api/events`, `PUT /api/events/{id}`, `POST /api/events/{id}/publish`, /cancel, /clone
  - `POST /api/festivals`, `POST /api/festivals/{id}/events`
- **Internal interface**
  - `GET /api/internal/events/{id}` (event and ticket types, used by Booking and Notification & Reporting)
- **Data owned**: Users, roles, events, festivals, ticket type definitions, notification outbox. Availability and listings are cached in Redis.
- **Communication**
  - Calls Booking (REST): availability for event pages (cached), cancellation of bookings when an event is cancelled
  - Called by Booking and Notification & Reporting (REST) for event data
  - Publishes notification messages: UserRegistered, EventCancelled
- **Patterns**: Builder, Prototype, Proxy, Composite (Section 5.2).

## 4.4 Booking Service

- **Responsibility**: Core of the business process. Validates reservation requests, keeps the authoritative ticket inventory, manages the booking and ticket lifecycle, orchestrates the booking saga by calling Payment, issues tickets with unique codes, handles cancellation and scanning.
- **Requirements**: FR-13 to FR-19, FR-23 (release part); NFR-03, NFR-07, NFR-08, NFR-09, NFR-10, NFR-13
- **Technology**: .NET, EF Core with optimistic concurrency, PostgreSQL (booking_db), HttpClientFactory with Polly, RabbitMQ (publisher only), background workers (outbox publisher, reservation expiry).
- **Public interface**
  - `POST /api/bookings` (reserve)
  - `POST /api/bookings/{id}/pay`
  - `GET /api/bookings/mine`, `GET /api/bookings/{id}`
  - `POST /api/bookings/{id}/cancel`
  - `POST /api/tickets/{code}/scan`
- **Internal interface**
  - `GET /api/internal/availability?eventId=`
  - `POST /api/internal/events/{id}/cancel-bookings`
  - `GET /api/internal/stats/sales?eventId=&from=&to=` and /stats/attendance (for reports)
  - `GET /api/internal/tickets/upcoming?from=&to=` (for reminders)
- **Data owned**: Inventory per ticket type or seat, bookings, tickets, booking process state, notification outbox.
- **Communication**
  - Calls Catalog (REST): event and ticket type data
  - Calls Payment (REST): price quote, payment, refund
  - Called by Catalog and Notification & Reporting (REST)
  - Publishes notification messages: TicketIssued, BookingCancelled, PaymentFailed, RefundCompleted
- **Patterns**: State, Command, Chain of Responsibility, Facade (Section 5.3).

## 4.5 Payment Service

- **Responsibility**: Computes the final price (quote), manages promo codes, processes payments through the selected provider, handles refunds and receipts. Payment requests carry an idempotency key, so a repeated request is processed only once.
- **Requirements**: FR-20 to FR-25; NFR-10, NFR-13, NFR-21
- **Technology**: .NET, EF Core, PostgreSQL (payment_db). Provider adapters are simulated.
- **Public interface**
  - `GET /api/payment-methods`
  - `GET /api/payments/{id}`
  - `POST /api/promo-codes`, `GET /api/promo-codes` (organizer)
- **Internal interface**
  - `POST /api/internal/payments/quote`
  - `POST /api/internal/payments` (with Idempotency-Key header)
  - `POST /api/internal/payments/{id}/refund`
  - `GET /api/internal/payments/stats?eventId=&from=&to=` (for reports)
- **Data owned**: Promo codes and their usage, payments, refunds, receipts, idempotency keys.
- **Communication**
  - Called by Booking and Notification & Reporting (REST)
  - Calls external payment providers through adapters (simulated)
  - Does not use the queue
- **Patterns**: Abstract Factory, Adapter, Strategy, Decorator (Section 5.4).

## 4.6 Notification & Reporting Service

- **Responsibility**: Consumes notification messages from the queue and sends them through the channels chosen by the user. Keeps a log of sent messages. Sends reminders 24 h before an event. Builds reports on demand by collecting data from the other services over REST and exports them.
- **Requirements**: FR-26 to FR-30; NFR-10, NFR-11, NFR-21
- **Technology**: .NET, EF Core, PostgreSQL (notification_db), RabbitMQ (consumer), HttpClientFactory with Polly, simulated SMTP/SMS/push providers, a PDF library for exports, a scheduled background job for reminders.
- **Public interface**
  - `GET /api/reports/sales?eventId=&from=&to=&format=pdf|csv`
  - `GET /api/reports/attendance?eventId=&format=`
  - `GET /api/notifications/preferences`, `PUT /api/notifications/preferences`
- **Data owned**: Notification log, user contact and preference copies, processed message ids (for idempotency).
- **Communication**
  - Consumes notification messages: UserRegistered, EventCancelled, TicketIssued, BookingCancelled, PaymentFailed, RefundCompleted
  - Calls Booking, Payment and Catalog (REST): report data, upcoming tickets for reminders, event details
  - Is the only consumer of the queue
- **Patterns**: Factory Method, Observer, Template Method (Section 5.5).

# 5. Design Patterns

## 5.1 Overview and selection criteria

Fifteen GoF design patterns are implemented, grouped by component: 4 creational, 5 structural and 6 behavioral, which satisfies the minimum of 3 per category and the target of 12 to 15 patterns in total. Singleton is not counted. A pattern is included only where it solves a real problem of the component, not to increase the count.

| **\#** | **Pattern**             | **Category** | **Component**            | **Used for**                                                   |
|--------|-------------------------|--------------|--------------------------|----------------------------------------------------------------|
| 1      | Builder                 | Creational   | Catalog & Identity       | Step-by-step construction of valid events                      |
| 2      | Prototype               | Creational   | Catalog & Identity       | Cloning an event as a template                                 |
| 3      | Abstract Factory        | Creational   | Payment                  | Families of payment provider objects                           |
| 4      | Factory Method          | Creational   | Notification & Reporting | Creation of channel-specific notifications                     |
| 5      | Proxy                   | Structural   | Catalog & Identity       | Caching and access control for the event repository            |
| 6      | Composite               | Structural   | Catalog & Identity       | Festival containing events                                     |
| 7      | Facade                  | Structural   | Booking                  | Simple entry point for the booking process                     |
| 8      | Adapter                 | Structural   | Payment                  | Uniform interface over different provider APIs                 |
| 9      | Decorator               | Structural   | Payment                  | Stackable price modifiers                                      |
| 10     | State                   | Behavioral   | Booking                  | Booking and ticket lifecycle                                   |
| 11     | Command                 | Behavioral   | Booking                  | Booking operations with undo/compensation                      |
| 12     | Chain of Responsibility | Behavioral   | Booking                  | Reservation validation pipeline                                |
| 13     | Strategy                | Behavioral   | Payment                  | Discount calculation and refund policies                       |
| 14     | Observer                | Behavioral   | Notification & Reporting | Reacting to notification messages with independent subscribers |
| 15     | Template Method         | Behavioral   | Notification & Reporting | Report export skeleton                                         |

*For each pattern the tables below give the problem (context and motivation), the solution (description) and the planned classes. Class names are preliminary and will be aligned with the code and the UML diagrams.*

## 5.2 Catalog & Identity Service

### 5.2.1 Builder

- **Category**: Creational
- **Where applied**: Creation of Event aggregates (and their TicketType collection) when an organizer defines an event.
- **Description**: A fluent EventBuilder assembles an event step by step (basic data, venue, schedule, ticket types, seating) and validates all invariants in Build(). An optional EventDirector provides ready-made recipes such as a concert or a conference.
- **Motivation**: An event has many mandatory and optional parts and strict rules (end after start, at least one ticket type, capacity at least the sum of ticket quantities). A constructor with many parameters is error-prone and hard to read. The builder guarantees that only valid events exist and keeps creation code readable.
- **Planned classes**: `IEventBuilder`, `EventBuilder`, `EventDirector`, `Event`, `TicketType`

### 5.2.2 Prototype

- **Category**: Creational
- **Where applied**: Duplication of an existing event to create a recurring event or a similar event (FR-09).
- **Description**: Event implements `IPrototype<Event>` with a Clone() method that performs a deep copy (ticket types, settings), assigns a new identifier, resets status to Draft and clears sales data. The new dates are applied afterwards. An EventTemplateRegistry stores named prototypes.
- **Motivation**: Organizers often create events that differ only slightly from previous ones. Copying is cheaper and less error-prone than re-entering all data, and the cloning logic stays in the class that knows its own structure.
- **Planned classes**: `IPrototype<T>`, `Event.Clone()`, `TicketType.Clone()`, `EventTemplateRegistry`

### 5.2.3 Proxy

- **Category**: Structural
- **Where applied**: In front of the event repository: IEventRepository is implemented by a real EF Core repository and by proxies around it.
- **Description**: CachingEventRepositoryProxy (virtual/caching proxy) checks Redis first and goes to the real repository only on a miss, then stores the result. AuthorizingEventRepositoryProxy (protection proxy) allows modification only to the owner organizer. Proxies have the same interface as the real object, so clients are unaware of them.
- **Motivation**: Caching and access control are cross-cutting concerns that should not pollute domain logic or the EF Core repository. The proxy adds them transparently and can be enabled or disabled by configuration, which also makes it easy to measure the effect of the cache (NFR-04).
- **Planned classes**: `IEventRepository`, `EfEventRepository`, `CachingEventRepositoryProxy`, `AuthorizingEventRepositoryProxy`

### 5.2.4 Composite

- **Category**: Structural
- **Where applied**: Festivals: an event that contains sub-events (FR-10).
- **Description**: EventComponent is the common abstraction with operations such as GetCapacity(), GetPriceRange(), GetSchedule() and Cancel(). SingleEvent is the leaf and Festival is the composite holding child components (which can be festivals themselves). The client treats a single event and a festival uniformly.
- **Motivation**: A festival is naturally a tree of events. Without Composite, every operation would need special cases for single events and groups. With it, new operations apply to both and the structure can be nested to any depth. The tree is stored with a self-referencing key.
- **Planned classes**: `EventComponent`, `SingleEvent`, `Festival`

## 5.3 Booking Service

### 5.3.1 State

- **Category**: Behavioral
- **Where applied**: Lifecycle of a booking and its tickets (FR-15).
- **Description**: Booking is the context and delegates behavior to a current IBookingState. Concrete states: ReservedState, PaidState, IssuedState, UsedState, ExpiredState, CancelledState, RefundedState. Each state defines which operations (pay, issue, scan, cancel, refund, expire) are allowed and which state follows; any other operation throws a domain exception.
- **Motivation**: The allowed behavior depends on the current state (a used ticket cannot be refunded, an expired booking cannot be paid). Implementing this with large if/switch blocks would spread the rules over many methods. State localizes each rule in one class, makes transitions explicit and easy to test, and new states can be added without changing existing ones.
- **Planned classes**: `IBookingState`, `ReservedState`, `PaidState`, `IssuedState`, `UsedState`, `ExpiredState`, `CancelledState`, `RefundedState`, `Booking`

### 5.3.2 Command

- **Category**: Behavioral
- **Where applied**: Operations on bookings: reserve, confirm payment, cancel, issue tickets.
- **Description**: Each operation is an object implementing IBookingCommand with Execute() and Undo(). Examples: ReserveTicketsCommand, PayBookingCommand, CancelBookingCommand. A CommandInvoker executes commands, stores them in an audit history and, in the saga, calls Undo() as the compensating action (for example releasing the reserved tickets).
- **Motivation**: The saga needs a uniform way to execute steps and to undo them when a later step fails. Command turns operations into objects that can be queued, logged, retried and undone, and decouples the caller (facade, message handler) from the implementation.
- **Planned classes**: `IBookingCommand`, `ReserveTicketsCommand`, `PayBookingCommand`, `CancelBookingCommand`, `CommandInvoker`, `CommandHistory`

### 5.3.3 Chain of Responsibility

- **Category**: Behavioral
- **Where applied**: Validation of a reservation request (FR-16).
- **Description**: An abstract ReservationValidationHandler holds a reference to the next handler. Chain: EventPublishedValidator, then AvailabilityValidator, then UserStatusValidator, then PerUserLimitValidator, then PromoCodeValidator. Each handler either rejects the request with a specific error or passes it on. PromoCodeValidator asks the Payment service (REST) whether the code is valid. The chain is assembled in the composition root.
- **Motivation**: There are many independent rules that change over time and differ between events. One long validation method is hard to extend and test. With a chain, each rule is a small class, the order is configurable, a new rule is added without modifying the others, and rejection reasons are precise.
- **Planned classes**: `ReservationValidationHandler`, `EventPublishedValidator`, `AvailabilityValidator`, `UserStatusValidator`, `PerUserLimitValidator`, `PromoCodeValidator`, `ReservationContext`

### 5.3.4 Facade

- **Category**: Structural
- **Where applied**: Entry point of the Booking application layer used by the controllers.
- **Description**: BookingFacade exposes a few simple operations (ReserveAsync, PayAsync, CancelAsync, ScanAsync) and hides the collaboration between the validation chain, the REST clients for Catalog and Payment, the inventory repository, the command invoker, the state machine and the notification outbox.
- **Motivation**: Completing a booking involves many subsystems and a precise order of steps. Controllers should not know this detail. The facade reduces coupling, gives a single place to demonstrate the process and keeps controllers thin.
- **Planned classes**: `IBookingFacade`, `BookingFacade`, `BookingsController`, `InternalBookingsController`

## 5.4 Payment Service

### 5.4.1 Abstract Factory

- **Category**: Creational
- **Where applied**: Creation of the objects needed for one payment method.
- **Description**: IPaymentProviderFactory declares CreateProcessor(), CreateValidator() and CreateReceiptFormatter(). Concrete factories CardPaymentFactory, PayPalPaymentFactory and BankTransferPaymentFactory each create a matching family. The payment service obtains the right factory from the chosen method and never depends on concrete classes.
- **Motivation**: Each payment method needs several objects that must be used together (a card validator must not be combined with a PayPal processor). The abstract factory guarantees compatible families and allows a new method to be added by adding one factory and its products (NFR-21).
- **Planned classes**: `IPaymentProviderFactory`, `CardPaymentFactory`, `PayPalPaymentFactory`, `BankTransferPaymentFactory`, `IPaymentProcessor`, `IPaymentValidator`, `IReceiptFormatter`

### 5.4.2 Adapter

- **Category**: Structural
- **Where applied**: Integration of external provider APIs (simulated) into the common IPaymentGateway port.
- **Description**: Each provider SDK has its own methods and data types (for example CardSdk.Charge(cardNumber, cents) versus PayPalClient.CreateOrder(...)). CardGatewayAdapter and PayPalGatewayAdapter implement IPaymentGateway and translate calls, results and error codes to the domain model.
- **Motivation**: The domain must not depend on third-party APIs, which differ and may change. The adapter acts as an anti-corruption layer and lets the system replace a provider, or use a simulator in tests, without touching business logic. Adapter translates one external API to our interface, whereas Abstract Factory chooses a family of objects; they work together.
- **Planned classes**: `IPaymentGateway`, `CardSdkClient (simulated)`, `CardGatewayAdapter`, `PayPalClient (simulated)`, `PayPalGatewayAdapter`

### 5.4.3 Strategy

- **Category**: Behavioral
- **Where applied**: Calculation of promo code discounts and selection of the refund policy.
- **Description**: IDiscountStrategy has implementations PercentageDiscountStrategy, FixedAmountDiscountStrategy and BulkDiscountStrategy. IRefundPolicy has FullRefundPolicy, PartialRefundPolicy and NoRefundPolicy, selected according to the time left before the event. The context classes (DiscountCalculator, RefundService) receive the strategy at runtime.
- **Motivation**: The algorithm to apply depends on data (promo type, time to event) and new variants appear often. Strategy removes conditional logic, allows each algorithm to be tested alone and lets organizers configure the behavior without code changes.
- **Planned classes**: `IDiscountStrategy`, `PercentageDiscountStrategy`, `FixedAmountDiscountStrategy`, `BulkDiscountStrategy`, `IRefundPolicy`, `FullRefundPolicy`, `PartialRefundPolicy`, `NoRefundPolicy`

### 5.4.4 Decorator

- **Category**: Structural
- **Where applied**: Price computation pipeline (FR-21).
- **Description**: IPriceCalculator has a base implementation BasePriceCalculator. Decorators wrap it and add behavior: EarlyBirdDiscountDecorator, PromoCodeDecorator (uses a discount strategy), ServiceFeeDecorator, VatDecorator. Each decorator calls the wrapped calculator, applies its own modification and adds a line to the price breakdown. The stack is built per request according to the event and the order.
- **Motivation**: Price modifiers are optional and can be combined in many ways. Subclasses for every combination would explode in number. Decorators are composed at runtime, keep each rule in its own class and naturally produce the itemized breakdown the user sees. Decorator layers additive modifiers, while Strategy selects one algorithm; both are used with different purposes.
- **Planned classes**: `IPriceCalculator`, `BasePriceCalculator`, `PriceCalculatorDecorator`, `EarlyBirdDiscountDecorator`, `PromoCodeDecorator`, `ServiceFeeDecorator`, `VatDecorator`, `PriceBreakdown`

## 5.5 Notification & Reporting Service

### 5.5.1 Factory Method

- **Category**: Creational
- **Where applied**: Creation of channel-specific notifications.
- **Description**: The abstract NotificationCreator declares the factory method CreateNotification(message) and a common Send() operation that uses it. EmailNotificationCreator, SmsNotificationCreator and PushNotificationCreator override it to create EmailNotification, SmsNotification and PushNotification (all INotification). The creator is selected from the user's preferences.
- **Motivation**: The code that decides to notify a user must not know how each channel builds and formats its message. Factory Method lets subclasses decide the concrete product, so a new channel is added by adding one creator and one product (NFR-21).
- **Planned classes**: `INotification`, `EmailNotification`, `SmsNotification`, `PushNotification`, `NotificationCreator`, `EmailNotificationCreator`, `SmsNotificationCreator`, `PushNotificationCreator`

### 5.5.2 Observer

- **Category**: Behavioral
- **Where applied**: Reaction to notification messages received from the queue.
- **Description**: The queue consumer passes each message to a DomainEventPublisher (the subject, also exposed as `IObservable<T>`), which notifies the registered subscribers: NotificationSubscriber (sends the message through the user's channels), DeliveryStatsSubscriber (records delivery statistics) and AuditLogSubscriber (stores a log entry). Subscribers are independent and can be added or removed without changing the publisher.
- **Motivation**: One message, such as TicketIssued, must trigger several independent reactions. Observer keeps them decoupled: the component that receives the message does not know how many parties are interested or what they do, and a failure in one subscriber is isolated from the others.
- **Planned classes**: `IEventSubscriber<T>`, `DomainEventPublisher`, `NotificationSubscriber`, `DeliveryStatsSubscriber`, `AuditLogSubscriber`

### 5.5.3 Template Method

- **Category**: Behavioral
- **Where applied**: Export of reports (FR-29).
- **Description**: The abstract ReportExporter defines the fixed algorithm in Export(): LoadData(), Transform(), Format(), Write(), with optional hooks such as AddHeader(). LoadData() retrieves the figures from the Booking and Payment services through REST clients. CsvReportExporter and PdfReportExporter (and optionally JsonReportExporter) override only the formatting and writing steps.
- **Motivation**: All export formats follow the same sequence and differ only in some steps. Template Method puts the common sequence in one place, avoids duplicated code and guarantees that every format is produced the same way.
- **Planned classes**: `ReportExporter`, `CsvReportExporter`, `PdfReportExporter`, `JsonReportExporter (optional)`, `ReportData`