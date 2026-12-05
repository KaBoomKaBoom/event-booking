# Event Booking & Ticketing Platform

A microservices-based event booking and ticketing platform built for a university course. Organizers
publish events and festivals; attendees browse, reserve, pay for and receive QR-coded tickets;
administrators manage accounts. Payment, email, SMS and push providers are **simulated end-to-end** —
no real card data or external provider is ever used.

The system is composed of four independently deployable .NET business services (each with its own
PostgreSQL database and hexagonal internal layering), a YARP API Gateway, a React/TypeScript frontend,
and a single durable RabbitMQ queue used only for asynchronous notifications. Booking inventory is
strongly consistent — concurrent reservations never oversell or double-assign a ticket.

## Table of contents

- [Core features](#core-features)
- [Running the project](#running-the-project)
- [Architecture and tech stack](#architecture-and-tech-stack)
- [Design patterns](#design-patterns)
- [Use case diagrams](#use-case-diagrams)
- [Class diagrams](#class-diagrams)
- [Component diagrams](#component-diagrams)
- [Sequence diagrams](#sequence-diagrams)
- [Activity diagrams](#activity-diagrams)

## Core features

- **Event & festival catalog** — organizers create, edit, publish, cancel and clone events; festivals
  group multiple events into one browsable, independently cancellable composite.
- **Accounts & roles** — registration/login with salted, slow-hashed passwords; opaque HttpOnly session
  (15 minutes) and refresh (7 days) cookies — never JWTs or bearer tokens; Attendee/Organizer/
  Administrator roles; account lockout after 5 failed logins in 15 minutes; CSRF protection on every
  cookie-authenticated state-changing request.
- **Strongly consistent reservations** — a 10-minute inventory hold with optimistic-concurrency retries
  guarantees zero overselling and zero duplicate seat assignment under concurrent load; a hard cap of 6
  tickets per user per event.
- **Promo codes** — percentage or fixed-amount discounts, usage caps, per-event validity windows.
- **Simulated payments** — Card/PayPal/BankTransfer providers, idempotent charge and refund, a
  full/partial/no-refund policy selected by cancellation timing. No real card data is ever processed or
  stored.
- **QR ticket issuance & door scanning** — a unique QR code per ticket with an accessible text fallback;
  a scan succeeds exactly once.
- **Notifications** — mandatory email, optional simulated SMS/push, and an in-app notification inbox;
  at-least-once delivery over a durable RabbitMQ queue with consumer-side deduplication, so a duplicate
  delivery is always harmless and a notification outage never blocks a booking.
- **Reporting** — organizer/administrator sales and attendance reports, CSV/PDF export.
- **Administration** — user search and organizer-status approval.
- **API Gateway** — a single YARP-based entry point: cookie-session validation and forwarding, coarse
  route authorization, 100 requests/minute/IP rate limiting, correlation IDs, Swagger aggregation.
  Internal (`/api/internal/*`) service-to-service endpoints are never gateway-routed.
- **React frontend** — a typed API client, correlation IDs on every call, a booking flow completable in
  five steps, usable down to 360px width, light/dark theme following the OS preference.

## Running the project

Requires Docker and Docker Compose. From a clean checkout:

```bash
cd deploy
cp .env.example .env
docker compose up --build
```

All values in `.env.example` are development-only defaults, not real secrets. Optionally set
`SEED_ADMIN_EMAIL`/`SEED_ADMIN_PASSWORD` in `.env` before the first run to seed an Administrator account
plus one published general-admission event.

Compose brings services up in dependency order via healthchecks (Postgres → Redis/RabbitMQ → the four
business APIs → the API Gateway → the frontend); the whole stack reaches healthy within about three
minutes. Once healthy:

| What | URL |
|---|---|
| **Frontend** (the application) | http://localhost:8080 |
| API Gateway (direct, for debugging) | http://localhost:8081 |
| RabbitMQ management UI | http://localhost:15672 |

No other container port is published to the host — Postgres, Redis and the four business APIs are
reachable only on the internal Docker network. EF Core migrations run automatically at each service's
own startup; no manual schema step is required. To stop: `docker compose down` (add `-v` to also drop
the Postgres/RabbitMQ volumes).

## Architecture and tech stack

Each business service follows the same hexagonal layering, with a strict inward dependency direction:

```
Api (controllers, HTTP DTOs, auth middleware)
  -> Application (use cases, orchestration, ports, validation)
    -> Domain (aggregates, value objects, invariants - no framework references)
Infrastructure (EF Core, Redis, RabbitMQ, internal REST clients, provider adapters) -> implements Application/Domain ports
```

Rules enforced across the whole solution:
- **Database-per-service** — each service owns one PostgreSQL database; no service ever reads another
  service's database, schema or EF entities directly.
- **REST for business data, one queue for notifications** — cross-service business calls use protected
  internal `/api/internal/*` REST endpoints (HttpClientFactory, correlation IDs, idempotency keys,
  wrapped in one shared Polly policy — 1s timeout, up to 2 retries with backoff for idempotent calls,
  circuit breaker after 5 consecutive failures). RabbitMQ carries only notification messages, at-least-
  once, with Catalog and Booking as the sole producers and Notification & Reporting as the sole consumer.
- **Booking is the saga orchestrator** — it alone holds the authoritative inventory, calls Payment and
  Catalog through internal REST, and drives the booking lifecycle (Reserved → Paid → Issued → Used, or
  Expired/Cancelled/Refunded) without any distributed transaction or distributed lock.

### Tech stack

| Layer | Technology |
|---|---|
| Backend runtime | .NET 10, ASP.NET Core 10 |
| Persistence | PostgreSQL 16 (one database per service), EF Core 10.0.15, Npgsql 10.0.4 |
| Cache | Redis 7, StackExchange.Redis 3.4.35 (Catalog & Identity's cache-aside layer only) |
| Messaging | RabbitMQ 3.13 (management image), RabbitMQ.Client 7.3.0, durable queue + publisher confirms |
| Resilience | Microsoft.Extensions.Http.Resilience 11.0.1 (Polly v8 under the hood) |
| Gateway | YARP (Yarp.ReverseProxy) 2.3.0 |
| Frontend | React 19.3, TypeScript ~7.0, Vite 8.4, react-router-dom 7.18, react-qr-code 2.2 |
| Frontend serving | nginx 1.27 (static build + reverse proxy to the gateway) |
| Deployment | Docker, Docker Compose |

### System architecture diagram

```mermaid
flowchart TB
    FE["React / TypeScript / Vite frontend<br/>served by nginx"] -->|"HTTPS /api/*"| GW["API Gateway (YARP)"]

    GW --> CI["Catalog & Identity service"]
    GW --> BK["Booking service"]
    GW --> NR["Notification & Reporting service"]

    BK -->|"internal REST + Polly"| CI
    BK -->|"internal REST + Polly"| PAY["Payment service"]
    NR -->|"internal REST + Polly"| CI
    NR -->|"internal REST + Polly"| BK

    CI --> PG[("PostgreSQL<br/>one database per service")]
    BK --> PG
    PAY --> PG
    NR --> PG
    CI --> REDIS[("Redis<br/>cache-aside")]

    CI -. publish .-> MQ[("RabbitMQ<br/>durable notification queue")]
    BK -. publish .-> MQ
    MQ -. consume .-> NR
```

Note that the gateway never routes to Payment directly — it is reachable only through Booking's
internal REST calls, matching CLAUDE.md's "Payment never consumes or publishes RabbitMQ messages" and
"services recheck authorization" rules.

## Design patterns

Twelve design patterns are implemented as real runtime behavior (not marker classes), four per business
service, matching the project's architectural requirements. Each entry below links to its real
implementation file.

### Catalog & Identity

#### Builder
[`Domain/Events/EventBuilder.cs`](src/Services/CatalogIdentity/Domain/Events/EventBuilder.cs) /
[`EventDirector.cs`](src/Services/CatalogIdentity/Domain/Events/EventDirector.cs)

Collects the many optional/required `Event` + `TicketType` fields across fluent calls and defers every
cross-field invariant check (schedule order, required fields, duplicate ticket types) to one `Build()`
call, so no code path can construct an invalid `Event` aggregate directly.

```csharp
public IEventBuilder WithSchedule(DateTimeOffset startsAt, DateTimeOffset endsAt) { ... return this; }

public Event Build(DateTimeOffset now)
{
    if (_ownerId is null) throw new DomainValidationException("Event owner is required.");
    if (_endsAt <= _startsAt) throw new DomainValidationException("Event end must be after start.");
    return Event.CreateDraft(_ownerId.Value, _title, ..., _ticketTypes, now);
}
```

#### Prototype
[`Domain/Events/Event.cs`](src/Services/CatalogIdentity/Domain/Events/Event.cs) (`Clone()`),
[`Application/Events/Commands/CloneEventHandler.cs`](src/Services/CatalogIdentity/Application/Events/Commands/CloneEventHandler.cs)

Recurring events need a deep, independent copy (new identity, Draft status, non-shared ticket-type
collection) without manually re-entering nested ticket configuration each time.

```csharp
public Event Clone()
{
    var clone = new Event { Id = Guid.NewGuid(), OwnerId = OwnerId, Status = EventStatus.Draft, Version = 0, ... };
    foreach (var ticketType in _ticketTypes)
        clone._ticketTypes.Add(ticketType.CloneForEvent(clone.Id));
    return clone;
}
```

#### Proxy
[`Infrastructure/Caching/CachingEventRepositoryProxy.cs`](src/Services/CatalogIdentity/Infrastructure/Caching/CachingEventRepositoryProxy.cs),
[`Infrastructure/Repositories/AuthorizingEventRepositoryProxy.cs`](src/Services/CatalogIdentity/Infrastructure/Repositories/AuthorizingEventRepositoryProxy.cs)

Layers Redis cache-aside and a second, independent ownership check transparently behind the same
`IEventRepository` port, without touching the EF adapter: `Ef -> Caching proxy -> Authorizing proxy`.

```csharp
public async Task<Event> GetForOwnerAsync(Guid id, Guid ownerId, CancellationToken ct)
{
    var @event = await inner.GetByIdAsync(id, ct) ?? throw new NotFoundException("Event not found.");
    if (!@event.IsOwnedBy(ownerId)) throw new ForbiddenException("You do not own this event.");
    return @event;
}
```

#### Composite
[`Domain/Events/EventComponent.cs`](src/Services/CatalogIdentity/Domain/Events/EventComponent.cs),
[`Domain/Events/SingleEvent.cs`](src/Services/CatalogIdentity/Domain/Events/SingleEvent.cs),
[`Domain/Festivals/Festival.cs`](src/Services/CatalogIdentity/Domain/Festivals/Festival.cs)

Lets a festival aggregate schedule, price range, ticket counts and cancellation across an arbitrary set
of child events while callers use the same `EventComponent` surface uniformly, whether it's one event or
a whole festival.

```csharp
public override void Cancel(string reason, DateTimeOffset now)
{
    foreach (var item in _items.Where(i => i.Status != EventStatus.Cancelled))
        item.Cancel(reason, now);
}
```

### Booking

#### State
[`Domain/Bookings/BookingState.cs`](src/Services/Booking/Domain/Bookings/BookingState.cs)

The booking/ticket lifecycle rules differ per status; `BookingOrder` never branches on `Status` itself —
it always asks the current `IBookingState` whether a transition is legal, so an illegal transition can't
silently creep in.

```csharp
public sealed class ReservedState : IBookingState
{
    public BookingStatus Status => BookingStatus.Reserved;
    public bool CanTransitionTo(BookingStatus target) =>
        target is BookingStatus.Paid or BookingStatus.Expired or BookingStatus.Cancelled;
}
```

#### Command
[`Application/Bookings/Saga/IBookingSagaCommand.cs`](src/Services/Booking/Application/Bookings/Saga/IBookingSagaCommand.cs)
(`QuoteCommand`, `ChargeCommand`, `IssueTicketsCommand`, `ReleaseInventoryCommand`)

The payment-confirmation saga (quote → charge → issue-or-release) needs auditable, retriable steps with
idempotent compensating undo if a later step fails.

```csharp
public async Task RunAsync(IBookingSagaCommand command, CancellationToken ct)
{
    try { await command.ExecuteAsync(ct); _history.Add(command); }
    catch { await CompensateAsync(ct); throw; }
}
```

#### Chain of Responsibility
[`Domain/Bookings/Validation/ReservationValidationHandler.cs`](src/Services/Booking/Domain/Bookings/Validation/ReservationValidationHandler.cs)

Reservation eligibility rules (event published, availability, user active, per-user limit, promo code)
stay independently testable and short-circuit on the first failure, wired in a fixed order:
`PublishedEventHandler → AvailabilityHandler → UserStatusHandler → PerUserLimitHandler → PromoCodeHandler`.

```csharp
public ReservationValidationFailure? Handle(ReservationContext context)
{
    var failure = Check(context);
    return failure ?? _next?.Handle(context);
}
```

#### Facade
[`Application/Bookings/BookingFacade.cs`](src/Services/Booking/Application/Bookings/BookingFacade.cs)

Hides the Chain-of-Responsibility validation, the saga Command invoker, the booking State machine and
the notification outbox behind one surface (`ReserveAsync`, `ConfirmPaymentAsync`, `CancelAsync`,
`ScanTicketAsync`), so controllers stay free of workflow logic.

### Payment

#### Abstract Factory
[`Domain/Providers/GatewayContracts.cs`](src/Services/Payment/Domain/Providers/GatewayContracts.cs)
(`IPaymentProviderFactory`), with `CardPaymentProviderFactory`, `PayPalPaymentProviderFactory`,
`BankTransferPaymentProviderFactory`

Each payment method needs a mutually compatible gateway/validator/receipt-formatter trio; application
code requests a whole family by `ProviderFamily` key without ever switching on concrete SDK types.

```csharp
public sealed class CardPaymentProviderFactory(SimulatedCardSdkClient sdk) : IPaymentProviderFactory
{
    public ProviderFamily Family => ProviderFamily.Card;
    public IPaymentGateway CreateGateway() => new CardGatewayAdapter(sdk);
    public IPaymentValidator CreateValidator() => new CardPaymentValidator();
    public IReceiptFormatter CreateReceiptFormatter() => new CardReceiptFormatter();
}
```

#### Adapter
[`Infrastructure/Providers/Card/CardGatewayAdapter.cs`](src/Services/Payment/Infrastructure/Providers/Card/CardGatewayAdapter.cs)
(and the PayPal/BankTransfer equivalents)

Each simulated provider SDK has its own incompatible method/error shape (minor units, decline codes);
the adapter normalizes all of them to the single domain `IPaymentGateway` port.

```csharp
public GatewayChargeResult Charge(GatewayChargeRequest request)
{
    var minorUnits = (long)(request.Amount.Amount * 100);
    var result = sdk.Authorize(request.ProviderToken, minorUnits, request.Amount.Currency);
    return result.Approved
        ? new GatewayChargeResult(true, result.AuthorizationCode, null)
        : new GatewayChargeResult(false, null, result.DeclineCode ?? "card_declined");
}
```

#### Strategy
[`Domain/Payments/RefundPolicy.cs`](src/Services/Payment/Domain/Payments/RefundPolicy.cs)
(`IRefundPolicy` / `FullRefundPolicy` / `PartialRefundPolicy` / `NoRefundPolicy` / `RefundPolicySelector`)

Booking decides *which* refund policy applies from event/cancellation timing; Payment only executes the
chosen policy's amount calculation, swapped in by a key rather than a conditional in the handler.

```csharp
public static IRefundPolicy Resolve(RefundPolicyKind kind, decimal partialRetainedFraction) => kind switch
{
    RefundPolicyKind.Full => new FullRefundPolicy(),
    RefundPolicyKind.Partial => new PartialRefundPolicy(partialRetainedFraction),
    RefundPolicyKind.None => new NoRefundPolicy(),
    _ => throw new DomainValidationException(...),
};
```

#### Decorator
[`Domain/Pricing/PriceCalculator.cs`](src/Services/Payment/Domain/Pricing/PriceCalculator.cs)

Optional price modifiers (early-bird, promo code, VAT, service fee) combine in many ways and each must
append its own breakdown line on top of a running subtotal — decorators compose exactly the modifiers
that apply, in a fixed order, without a combinatorial class explosion.

```csharp
IPriceCalculator calculator = new BasePriceCalculator();
calculator = new EarlyBirdPriceDecorator(calculator);
calculator = new PromoPriceDecorator(calculator);
calculator = new VatPriceDecorator(calculator);
calculator = new ServiceFeePriceDecorator(calculator);
```

### Notification & Reporting

#### Factory Method
[`Domain/Notifications/NotificationCreator.cs`](src/Services/NotificationReporting/Domain/Notifications/NotificationCreator.cs)
(`EmailNotificationCreator`, `SmsNotificationCreator`, `PushNotificationCreator`, `InAppNotificationCreator`)

The notification subscriber stays channel-agnostic while each channel needs its own product shape (HTML
body for email, terse 160-char SMS text, etc.), isolated behind one abstract creator type.

```csharp
public sealed class EmailNotificationCreator : NotificationCreator
{
    public override NotificationChannel Channel => NotificationChannel.Email;
    public override NotificationProduct Create(Guid recipientUserId, string recipientContact, NotificationContent content) =>
        new EmailNotificationProduct(recipientUserId, recipientContact, content.Subject, $"<p>{content.Body}</p>");
}
```

#### Observer
[`Application/Events/NotificationEventPublisher.cs`](src/Services/NotificationReporting/Application/Events/NotificationEventPublisher.cs)
(`INotificationEventSubscriber`: `NotificationSendingSubscriber`, `ReportingSubscriber`, `AuditSubscriber`,
`BookingCascadeSubscriber`)

One consumed RabbitMQ message (e.g. `TicketIssued`) independently drives notification sending, reporting
projections and audit logging; per-subscriber try/catch ensures one failing channel never blocks another.

```csharp
foreach (var subscriber in subscribers)
{
    try { await invoke(subscriber, cancellationToken); }
    catch (Exception ex) { logger.LogWarning(ex, "Subscriber {Subscriber} failed...", subscriber.GetType().Name); }
}
```

#### Template Method
[`Application/Reporting/Export/ReportExporter.cs`](src/Services/NotificationReporting/Application/Reporting/Export/ReportExporter.cs)
(`CsvReportExporter`, `PdfReportExporter`)

CSV and PDF exports share the same load/transform pipeline over report rows and only differ in final
formatting and byte-writing; the base class fixes the step order and each format overrides only
`Format`/`Write`.

```csharp
public ExportedReport Export(string reportTitle, DateTimeOffset generatedAt, ...)
{
    var loaded = LoadData(rows);
    var transformed = Transform(loaded);
    var formatted = Format(reportTitle, generatedAt, columns, transformed);
    return Write(formatted);
}
```

## Use case diagrams

**Visitor** (anonymous):

```mermaid
flowchart LR
    Visitor[Visitor / Anonymous]
    subgraph System["Event Booking & Ticketing Platform"]
        V1([Browse published events])
        V2([Browse festivals])
        V3([Register account])
        V4([Log in])
    end
    Visitor --> V1
    Visitor --> V2
    Visitor --> V3
    Visitor --> V4
```

**Attendee:**

```mermaid
flowchart LR
    Attendee[Attendee]
    subgraph System["Event Booking & Ticketing Platform"]
        A1([Reserve tickets])
        A2([Apply promo code])
        A3([Pay for a booking])
        A4([Cancel a booking])
        A5([View tickets / QR codes])
        A6([Receive notifications])
        A7([Manage notification preferences])
    end
    Attendee --> A1
    Attendee --> A2
    Attendee --> A3
    Attendee --> A4
    Attendee --> A5
    Attendee --> A6
    Attendee --> A7
```

**Organizer:**

```mermaid
flowchart LR
    Organizer[Organizer]
    subgraph System["Event Booking & Ticketing Platform"]
        O1([Create / edit / publish event])
        O2([Clone event])
        O3([Cancel event])
        O4([Manage festivals])
        O5([Create promo codes])
        O6([Scan tickets at the door])
        O7([View sales & attendance reports])
    end
    Organizer --> O1
    Organizer --> O2
    Organizer --> O3
    Organizer --> O4
    Organizer --> O5
    Organizer --> O6
    Organizer --> O7
```

**Administrator:**

```mermaid
flowchart LR
    Administrator[Administrator]
    subgraph System["Event Booking & Ticketing Platform"]
        D1([Search users])
        D2([Approve organizer status])
        D3([Scan tickets at the door])
        D4([View sales & attendance reports - any event])
    end
    Administrator --> D1
    Administrator --> D2
    Administrator --> D3
    Administrator --> D4
```

## Class diagrams

### Catalog & Identity

```mermaid
classDiagram
    class Event {
        +Guid Id
        +Guid OwnerId
        +EventStatus Status
        +string Title
        +string Venue
        +DateTimeOffset StartsAt
        +DateTimeOffset EndsAt
        +AdmissionMode AdmissionMode
        +int Version
        +Publish(now)
        +Cancel(reason, now)
        +Clone() Event
        +EditDraft(...)
    }
    class TicketType {
        +Guid Id
        +Guid EventId
        +string Name
        +Money Price
        +int Quantity
        +Clone() TicketType
    }
    class EventComponent {
        <<abstract>>
        +Guid Id
        +string Title
        +EventStatus Status
        +GetSchedule()
        +GetPriceRange()
        +Cancel(reason, now)
    }
    class SingleEvent {
        +Event Event
    }
    class Festival {
        +Guid Id
        +Guid OwnerId
        +string Title
        +AddItem(item)
        +RemoveItem(id)
    }
    class User {
        +Guid Id
        +string NormalizedEmail
        +string PasswordHash
        +UserRole Role
        +UserStatus Status
        +bool OrganizerApproved
        +int FailedLoginCount
        +RecordFailedLogin(now)
        +ApproveOrganizer()
    }
    class Session {
        +Guid Id
        +Guid UserId
        +string TokenHash
        +DateTimeOffset ExpiresAt
        +IsValid(now) bool
        +Revoke(now)
    }
    class RefreshToken {
        +Guid Id
        +Guid UserId
        +Guid FamilyId
        +string TokenHash
        +IssueRotated(...)
        +Revoke(now)
    }
    class Money {
        <<value object>>
        +decimal Amount
        +string Currency
    }
    class EventBuilder {
        +WithTitle(title) IEventBuilder
        +WithSchedule(start, end) IEventBuilder
        +AddTicketType(...) IEventBuilder
        +Build(now) Event
    }

    Event "1" *-- "many" TicketType : composition
    EventComponent <|-- SingleEvent
    EventComponent <|-- Festival
    SingleEvent "1" --> "1" Event
    Festival "1" o-- "many" EventComponent : aggregation
    User "1" --> "many" Session : by UserId
    User "1" --> "many" RefreshToken : by UserId
    TicketType --> Money
    EventBuilder ..> Event : builds
```

### Booking

```mermaid
classDiagram
    class BookingOrder {
        +Guid Id
        +Guid UserId
        +Guid EventId
        +BookingStatus Status
        +BookingPaymentStatus PaymentStatus
        +Money Total
        +DateTimeOffset ExpiresAt
        +int Version
        +CreateReserved(...) BookingOrder
        +AttachQuote(quoteId, total)
        +MarkPaid(paymentId)
        +IssueTickets(qrFactory, now)
        +Cancel()
        +ScanTicket(qrCode, now)
    }
    class BookingItem {
        +Guid Id
        +Guid TicketTypeId
        +int Quantity
        +Money UnitPrice
    }
    class Ticket {
        +Guid Id
        +Guid TicketTypeId
        +string QrCode
        +TicketStatus Status
        +DateTimeOffset IssuedAt
        +Scan(now)
    }
    class InventoryBucket {
        +Guid EventId
        +Guid TicketTypeId
        +int TotalQuantity
        +int HeldQuantity
        +int SoldQuantity
        +int Version
        +Hold(qty)
        +ReleaseHeld(qty)
        +ConfirmHold(qty)
    }
    class IBookingState {
        <<interface>>
        +BookingStatus Status
        +CanTransitionTo(target) bool
    }
    class ReservedState
    class PaidState
    class IssuedState
    class UsedState
    class ExpiredState
    class CancelledState
    class RefundedState
    class ReservationValidationHandler {
        <<abstract>>
        +SetNext(next) ReservationValidationHandler
        +Handle(context) ReservationValidationFailure
    }
    class PublishedEventHandler
    class AvailabilityHandler
    class UserStatusHandler
    class PerUserLimitHandler
    class PromoCodeHandler
    class IBookingSagaCommand {
        <<interface>>
        +ExecuteAsync()
        +UndoAsync()
    }
    class QuoteCommand
    class ChargeCommand
    class IssueTicketsCommand
    class ReleaseInventoryCommand
    class BookingCommandInvoker {
        +RunAsync(command)
    }
    class BookingFacade {
        +ReserveAsync(command)
        +ConfirmPaymentAsync(command)
        +CancelAsync(command)
        +ScanTicketAsync(command)
    }

    BookingOrder "1" *-- "many" BookingItem
    BookingOrder "1" *-- "many" Ticket
    IBookingState <|.. ReservedState
    IBookingState <|.. PaidState
    IBookingState <|.. IssuedState
    IBookingState <|.. UsedState
    IBookingState <|.. ExpiredState
    IBookingState <|.. CancelledState
    IBookingState <|.. RefundedState
    BookingOrder --> IBookingState : current state
    ReservationValidationHandler <|-- PublishedEventHandler
    ReservationValidationHandler <|-- AvailabilityHandler
    ReservationValidationHandler <|-- UserStatusHandler
    ReservationValidationHandler <|-- PerUserLimitHandler
    ReservationValidationHandler <|-- PromoCodeHandler
    IBookingSagaCommand <|.. QuoteCommand
    IBookingSagaCommand <|.. ChargeCommand
    IBookingSagaCommand <|.. IssueTicketsCommand
    IBookingSagaCommand <|.. ReleaseInventoryCommand
    BookingCommandInvoker ..> IBookingSagaCommand : executes
    BookingFacade ..> ReservationValidationHandler : builds chain
    BookingFacade ..> BookingCommandInvoker : runs saga
    BookingFacade ..> BookingOrder
```

### Payment

```mermaid
classDiagram
    class PaymentTransaction {
        +Guid Id
        +Guid BookingId
        +ProviderFamily ProviderFamily
        +Money Amount
        +string IdempotencyKey
        +PaymentStatus Status
        +MarkSucceeded(ref, now)
        +MarkFailed(reason, now)
    }
    class Receipt {
        +Guid Id
        +Guid PaymentId
        +string ReceiptNumber
        +Money Amount
    }
    class Refund {
        +Guid Id
        +Guid PaymentId
        +RefundPolicyKind Policy
        +Money Amount
        +RefundStatus Status
    }
    class Quote {
        +Guid Id
        +Guid BookingId
        +Money Total
        +DateTimeOffset ExpiresAt
    }
    class QuoteLine {
        +Guid TicketTypeId
        +int Quantity
        +Money UnitPrice
    }
    class PriceBreakdownLine {
        +string Label
        +Money Amount
    }
    class PromoCode {
        +Guid Id
        +string NormalizedCode
        +PromoDiscountType DiscountType
        +int MaxUses
        +int ConsumedUses
        +IsValidFor(eventId, now) bool
        +ReserveUsage(expectedVersion)
    }
    class PromoUsage {
        +Guid PromoCodeId
        +Guid BookingId
        +bool Released
    }
    class IPriceCalculator {
        <<interface>>
        +Calculate(context) PriceCalculationResult
    }
    class BasePriceCalculator
    class PriceCalculatorDecorator {
        <<abstract>>
    }
    class EarlyBirdPriceDecorator
    class PromoPriceDecorator
    class VatPriceDecorator
    class ServiceFeePriceDecorator
    class IRefundPolicy {
        <<interface>>
        +CalculateRefund(amount) Money
    }
    class FullRefundPolicy
    class PartialRefundPolicy
    class NoRefundPolicy
    class IPaymentProviderFactory {
        <<interface>>
        +Family ProviderFamily
        +CreateGateway() IPaymentGateway
        +CreateValidator() IPaymentValidator
        +CreateReceiptFormatter() IReceiptFormatter
    }
    class CardPaymentProviderFactory
    class PayPalPaymentProviderFactory
    class BankTransferPaymentProviderFactory
    class IPaymentGateway {
        <<interface>>
        +Charge(request) GatewayChargeResult
        +Refund(request) GatewayRefundResult
    }
    class CardGatewayAdapter
    class PayPalGatewayAdapter
    class BankTransferGatewayAdapter

    Quote "1" *-- "many" QuoteLine
    Quote "1" *-- "many" PriceBreakdownLine
    PaymentTransaction "1" --> "0..1" Receipt : by PaymentId
    PaymentTransaction "1" --> "many" Refund : by PaymentId
    PromoCode "1" --> "many" PromoUsage : by PromoCodeId
    IPriceCalculator <|.. BasePriceCalculator
    IPriceCalculator <|.. PriceCalculatorDecorator
    PriceCalculatorDecorator <|-- EarlyBirdPriceDecorator
    PriceCalculatorDecorator <|-- PromoPriceDecorator
    PriceCalculatorDecorator <|-- VatPriceDecorator
    PriceCalculatorDecorator <|-- ServiceFeePriceDecorator
    PriceCalculatorDecorator o-- IPriceCalculator : wraps
    IRefundPolicy <|.. FullRefundPolicy
    IRefundPolicy <|.. PartialRefundPolicy
    IRefundPolicy <|.. NoRefundPolicy
    IPaymentProviderFactory <|.. CardPaymentProviderFactory
    IPaymentProviderFactory <|.. PayPalPaymentProviderFactory
    IPaymentProviderFactory <|.. BankTransferPaymentProviderFactory
    IPaymentGateway <|.. CardGatewayAdapter
    IPaymentGateway <|.. PayPalGatewayAdapter
    IPaymentGateway <|.. BankTransferGatewayAdapter
    CardPaymentProviderFactory ..> CardGatewayAdapter : creates
```

### Notification & Reporting

```mermaid
classDiagram
    class NotificationPreferences {
        +Guid UserId
        +string EmailAddress
        +string PhoneNumber
        +bool SmsEnabled
        +bool PushEnabled
        +UpdateChannelPreferences(sms, push)
    }
    class NotificationDelivery {
        +Guid Id
        +Guid SourceMessageId
        +Guid RecipientUserId
        +NotificationChannel Channel
        +NotificationDeliveryStatus Status
        +bool IsRead
        +MarkRead(now)
    }
    class ProcessedNotificationMessage {
        +Guid MessageId
        +string MessageType
        +DateTimeOffset ProcessedAt
    }
    class SalesProjection {
        +Guid EventId
        +Guid TicketTypeId
        +int TicketsSold
        +ApplyTicketIssued(now)
        +ApplyRefundOrCancellation(qty, now)
    }
    class AttendanceProjection {
        +Guid EventId
        +Guid TicketTypeId
        +int TicketsIssued
        +int TicketsScanned
        +ApplyTicketScanned(now)
    }
    class NotificationCreator {
        <<abstract>>
        +NotificationChannel Channel
        +Create(userId, contact, content) NotificationProduct
    }
    class EmailNotificationCreator
    class SmsNotificationCreator
    class PushNotificationCreator
    class InAppNotificationCreator
    class NotificationProduct {
        <<abstract>>
        +Guid RecipientUserId
        +string RecipientContact
    }
    class EmailNotificationProduct
    class SmsNotificationProduct
    class PushNotificationProduct
    class InAppNotificationProduct
    class INotificationEventSubscriber {
        <<interface>>
        +HandleTicketIssuedAsync(...)
        +HandleBookingCancelledAsync(...)
    }
    class NotificationSendingSubscriber
    class ReportingSubscriber
    class AuditSubscriber
    class BookingCascadeSubscriber
    class NotificationEventPublisher {
        +DispatchAsync(...)
    }
    class ReportExporter {
        <<abstract>>
        +Export(title, rows) ExportedReport
    }
    class CsvReportExporter
    class PdfReportExporter

    NotificationCreator <|-- EmailNotificationCreator
    NotificationCreator <|-- SmsNotificationCreator
    NotificationCreator <|-- PushNotificationCreator
    NotificationCreator <|-- InAppNotificationCreator
    NotificationCreator ..> NotificationProduct : creates
    NotificationProduct <|-- EmailNotificationProduct
    NotificationProduct <|-- SmsNotificationProduct
    NotificationProduct <|-- PushNotificationProduct
    NotificationProduct <|-- InAppNotificationProduct
    INotificationEventSubscriber <|.. NotificationSendingSubscriber
    INotificationEventSubscriber <|.. ReportingSubscriber
    INotificationEventSubscriber <|.. AuditSubscriber
    INotificationEventSubscriber <|.. BookingCascadeSubscriber
    NotificationEventPublisher "1" --> "many" INotificationEventSubscriber : notifies
    NotificationSendingSubscriber ..> NotificationCreator : uses
    NotificationSendingSubscriber ..> NotificationDelivery : persists
    ReportExporter <|-- CsvReportExporter
    ReportExporter <|-- PdfReportExporter
```

## Component diagrams

Internal component layout of the Booking service (the saga orchestrator), representative of the same
hexagonal layering applied uniformly across all four business services:

```mermaid
flowchart TB
    subgraph API["Api layer"]
        BC[BookingsController]
        TC[TicketsController]
        IC[InternalController]
    end
    subgraph APP["Application layer"]
        BF[BookingFacade]
        CHAIN[Reservation validation chain]
        SAGA[Saga commands + BookingCommandInvoker]
    end
    subgraph DOM["Domain layer"]
        BO["BookingOrder / Ticket / InventoryBucket"]
        STATE[IBookingState hierarchy]
    end
    subgraph INFRA["Infrastructure layer"]
        REPO[EF repositories]
        CATC["ICatalogEventClient / ICatalogUserClient"]
        PAYC[IPaymentClient]
        OUTBOX["NotificationOutboxWriter + RabbitMQ publisher"]
    end
    DB[("Booking PostgreSQL")]
    CATSVC[Catalog & Identity service]
    PAYSVC[Payment service]
    MQ[("RabbitMQ")]

    BC --> BF
    TC --> BF
    IC --> BF
    BF --> CHAIN
    BF --> SAGA
    BF --> BO
    SAGA --> BO
    BO --> STATE
    BF --> REPO
    BF --> CATC
    BF --> PAYC
    BF --> OUTBOX
    REPO --> DB
    CATC -. internal REST .-> CATSVC
    PAYC -. internal REST .-> PAYSVC
    OUTBOX -. publish .-> MQ
```

## Sequence diagrams

### Registration

```mermaid
sequenceDiagram
    actor U as Visitor
    participant FE as Frontend
    participant GW as API Gateway
    participant CI as Catalog & Identity
    participant DB as Catalog DB

    U->>FE: Fill registration form
    FE->>GW: POST /api/auth/register
    GW->>CI: forward (public route)
    CI->>CI: RegisterUserHandler: validate, hash password
    CI->>DB: INSERT User + NotificationOutbox(UserRegistered)
    CI-->>FE: 200 RegisterResponse(userId)
```

### Login

```mermaid
sequenceDiagram
    actor U as Visitor
    participant FE as Frontend
    participant GW as API Gateway
    participant CI as Catalog & Identity
    participant DB as Catalog DB

    U->>FE: Submit credentials
    FE->>GW: POST /api/auth/login
    GW->>CI: forward (public route)
    CI->>CI: LoginHandler: verify password, check lockout
    CI->>DB: INSERT Session + RefreshToken
    CI-->>FE: Set-Cookie session/refresh/csrf + 200 LoginResponse
```

### Reservation and payment (the core booking saga)

```mermaid
sequenceDiagram
    actor A as Attendee
    participant FE as Frontend
    participant GW as API Gateway
    participant BK as Booking Service
    participant CAT as Catalog & Identity
    participant PAY as Payment Service
    participant MQ as RabbitMQ

    A->>FE: Select tickets, Reserve
    FE->>GW: POST /api/bookings
    GW->>BK: forward (session validated)
    BK->>CAT: GET /internal/events/{id}
    CAT-->>BK: event + ticket types
    BK->>CAT: GET /internal/users/{id}
    CAT-->>BK: user status
    BK->>BK: Chain of Responsibility: Published, Availability, UserStatus, PerUserLimit, PromoCode
    BK->>BK: Hold inventory, create Booking (Reserved)
    BK-->>FE: 200 ReserveResponse(bookingId, expiresAt)

    A->>FE: Pay
    FE->>GW: POST /api/bookings/{id}/pay
    GW->>BK: forward
    BK->>PAY: POST /internal/payments/quote
    PAY-->>BK: Quote (Decorator pricing chain)
    BK->>PAY: POST /internal/payments (idempotency key)
    PAY->>PAY: Abstract Factory -> Adapter.Charge()
    PAY-->>BK: PaymentResult(success)
    alt payment succeeded
        BK->>BK: State: Reserved -> Paid -> Issued, generate QR tickets
        BK->>MQ: enqueue TicketIssued (outbox)
    else payment failed
        BK->>BK: Release held inventory, State -> Cancelled
        BK->>MQ: enqueue PaymentFailed (outbox)
    end
    BK-->>FE: 200 PayResponse(status)
```

### Notification delivery

```mermaid
sequenceDiagram
    participant OUT as Outbox Publisher
    participant MQ as RabbitMQ (durable queue)
    participant NR as Notification & Reporting
    participant DB as Notification DB

    OUT->>MQ: publish NotificationMessageEnvelope (publisher confirm)
    MQ->>NR: deliver message
    NR->>DB: IsProcessed(messageId)?
    alt already processed
        NR->>MQ: ack (no-op)
    else not processed
        NR->>NR: Observer: dispatch to subscribers
        NR->>NR: NotificationSendingSubscriber -> Factory Method (Email/SMS/Push/InApp)
        NR->>NR: ReportingSubscriber -> update projections
        NR->>DB: persist deliveries + ProcessedMessage (one transaction)
        NR->>MQ: ack
    end
```

### Ticket scan at the door

```mermaid
sequenceDiagram
    actor O as Organizer / Administrator
    participant FE as Frontend
    participant GW as API Gateway
    participant BK as Booking Service
    participant MQ as RabbitMQ

    O->>FE: Enter/scan ticket code
    FE->>GW: POST /api/tickets/{code}/scan
    GW->>BK: forward (role re-checked at service)
    BK->>BK: find ticket by QR
    alt ticket Issued
        BK->>BK: State: Issued -> Used
        BK->>MQ: enqueue TicketScanned
        BK-->>FE: 200 ScanResponse(Used)
    else already Used/Cancelled
        BK-->>FE: 409 invalid transition
    end
```

## Activity diagrams

### Reservation

```mermaid
flowchart TD
    Start([Start: Attendee selects tickets]) --> Fetch[Fetch event + user from Catalog]
    Fetch --> Published{Event published?}
    Published -- No --> Fail1[Reject: event not available]
    Published -- Yes --> Avail{Enough inventory?}
    Avail -- No --> Fail2[Reject: insufficient availability]
    Avail -- Yes --> Active{User active?}
    Active -- No --> Fail3[Reject: inactive user]
    Active -- Yes --> Limit{Within per-user limit?}
    Limit -- No --> Fail4[Reject: limit exceeded]
    Limit -- Yes --> Promo{Promo code valid, if supplied?}
    Promo -- No --> Fail5[Reject: invalid promo code]
    Promo -- Yes --> Hold[Hold inventory atomically]
    Hold --> Create["Create Booking (Reserved, expiresAt)"]
    Create --> End([End: booking returned])
```

### Payment

```mermaid
flowchart TD
    Start([Start: Attendee pays]) --> Status{Booking still Reserved and not expired?}
    Status -- No --> Reject[409 Conflict]
    Status -- Yes --> EventCheck{Event still published?}
    EventCheck -- No --> Release1[Release inventory, cancel booking]
    Release1 --> NotifyFail[Enqueue BookingCancelled]
    EventCheck -- Yes --> Quote["Quote: Base + EarlyBird + Promo + VAT + ServiceFee"]
    Quote --> Charge["Charge via provider (Abstract Factory / Adapter)"]
    Charge --> Success{Charge succeeded?}
    Success -- Yes --> Paid["State: Reserved -> Paid"]
    Paid --> Issue["Issue tickets with QR codes, State -> Issued"]
    Issue --> Confirm[Confirm inventory hold to sold]
    Confirm --> NotifySuccess[Enqueue TicketIssued per ticket]
    NotifySuccess --> End1([End: tickets issued])
    Success -- No --> ReleaseInv[Release held inventory]
    ReleaseInv --> Fail["State -> Cancelled, PaymentStatus -> Failed"]
    Fail --> NotifyFailed[Enqueue PaymentFailed]
    NotifyFailed --> End2([End: payment failed])
```

### Notification consumption

```mermaid
flowchart TD
    Start([RabbitMQ delivers message]) --> Dedup{Already processed?}
    Dedup -- Yes --> Ack1[Ack, no effect]
    Dedup -- No --> Dispatch["Dispatch to subscribers (Sending, Reporting, Audit, Cascade)"]
    Dispatch --> Channels[For each enabled channel]
    Channels --> Create[Factory Method creates notification product]
    Create --> Send[Simulated send]
    Send --> Persist["Persist delivery + mark processed (one transaction)"]
    Persist --> Ack2[Ack]
```

### Ticket scan

```mermaid
flowchart TD
    Start([Door staff scans/enters code]) --> Find{Ticket found?}
    Find -- No --> NotFound[404 Not found]
    Find -- Yes --> StatusCheck{Ticket status is Issued?}
    StatusCheck -- No --> Reject[409 Invalid transition]
    StatusCheck -- Yes --> MarkUsed[Mark ticket Used]
    MarkUsed --> AllUsed{All booking tickets non-Issued?}
    AllUsed -- Yes --> BookingUsed["Booking status -> Used"]
    AllUsed -- No --> Keep[Booking status unchanged]
    BookingUsed --> Notify[Enqueue TicketScanned]
    Keep --> Notify
    Notify --> End([Admit attendee])
```
