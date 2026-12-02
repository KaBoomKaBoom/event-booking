# Design-Pattern Implementation Catalogue

This catalogue expands the 15 source-assigned GoF patterns. A pattern is accepted only when it participates in runtime behavior, is registered at the composition root where needed, and has a behavior-focused unit test. Names are the source's planned names; implementation may use namespaces to avoid collisions.

## Catalog & Identity

### 1. Builder

- **Problem:** Events have required and optional fields, ticket types and seating rules; large constructors permit invalid combinations.
- **Participants:** `IEventBuilder` defines fluent operations; `EventBuilder` stores draft parts and `Build()` validates; `EventDirector` provides concert/conference recipes; `Event` and `TicketType` are resulting aggregates.
- **Collaboration/creation:** Application command creates a builder through DI, applies request fields, then calls `Build`; only the builder creates a valid aggregate.
- **Failure/edge cases:** missing ticket type, end before start, non-positive quantity/price, capacity mismatch, duplicate ticket type. `Build` returns domain validation errors.
- **Manual proof:** inspect valid composition and each invalid invariant; confirm controller/application code does not call an invalid multi-argument constructor.

### 2. Prototype

- **Problem:** Recurring events need a safe deep copy without re-entering nested ticket configuration.
- **Participants:** `IPrototype<Event>`, `Event.Clone`, `TicketType.Clone`, `EventTemplateRegistry`.
- **Collaboration/creation:** Catalog loads an owned source event, clones it, applies new schedule, assigns a new ID, Draft status and empty sales data.
- **Failure/edge cases:** clone cannot cross organizer ownership; no shared mutable ticket collections; new dates must be revalidated.
- **Manual proof:** inspect clone behavior for independent mutable collections, new identity/status, and publish-after-validation flow.

### 3. Proxy

- **Problem:** Caching and ownership checks should not pollute the EF repository.
- **Participants:** `IEventRepository`, `EfEventRepository`, `CachingEventRepositoryProxy`, `AuthorizingEventRepositoryProxy`.
- **Collaboration/creation:** DI composes authorizing proxy around caching proxy around the real adapter. All expose the same port.
- **Failure/edge cases:** cache outage falls through to DB; stale write invalidates keys; unauthorized mutation is rejected before adapter call.
- **Manual proof:** inspect cache hit/miss/outage behavior and authorization before the EF adapter.

### 4. Composite

- **Problem:** A festival contains events and should support capacity, price range, schedule and cancel operations uniformly.
- **Participants:** `EventComponent`, `SingleEvent` leaf, `Festival` composite.
- **Collaboration/creation:** Application creates leaves/composites through a factory/aggregate constructor and persists local self-referencing links; callers use `EventComponent`.
- **Failure/edge cases:** cycles, duplicate children, cross-organizer children, empty festival and child cancellation policy must be rejected or explicitly configured.
- **Manual proof:** inspect nested capacity/price/schedule aggregation, uniform cancellation, and persistence tree behavior.

## Booking

### 5. State

- **Problem:** Booking/ticket operations differ by lifecycle state.
- **Participants:** `Booking` context, `IBookingState`, `ReservedState`, `PaidState`, `IssuedState`, `UsedState`, `ExpiredState`, `CancelledState`, `RefundedState`.
- **Collaboration/creation:** `Booking` delegates command methods to current state; a state transition replaces the state after invariant checks. DI supplies stateless state objects or a state factory.
- **Failure/edge cases:** pay expired, issue unpaid, refund used, scan cancelled, or double transition produces a domain conflict and no persistence effect.
- **Manual proof:** inspect the transition matrix and confirm state behavior is invoked by `BookingFacade`, not merely instantiated.

### 6. Command

- **Problem:** Synchronous saga steps need auditability, retry and compensating undo.
- **Participants:** `IBookingCommand` with `Execute/Undo`, `ReserveTicketsCommand`, `ConfirmPaymentCommand`, `CancelBookingCommand`, `CommandInvoker`, `CommandHistory`.
- **Collaboration/creation:** Facade creates commands using injected REST ports and repositories; invoker executes and records; compensation invokes idempotent Undo.
- **Failure/edge cases:** retry after partial completion, undo after restart, duplicate undo, and a non-compensatable external result must be represented in saga state.
- **Manual proof:** inspect execute/undo reservation compensation, correlation history, and duplicate-undo behavior.

### 7. Chain of Responsibility

- **Problem:** Reservation rules must remain independently testable and ordered.
- **Participants:** `ReservationValidationHandler`, `EventPublishedValidator`, `AvailabilityValidator`, `UserStatusValidator`, `PerUserLimitValidator`, `PromoCodeValidator`, `ReservationContext`.
- **Collaboration/creation:** Composition root constructs the ordered chain and injects read ports. Each handler either returns a specific error or calls `next`.
- **Failure/edge cases:** first failure short-circuits; missing next is a valid terminal; a rule must not mutate inventory.
- **Manual proof:** inspect each handler, ordering, short-circuit behavior, and composition-root registration.

### 8. Facade

- **Problem:** Controllers should not coordinate validation, inventory, Catalog/Payment REST calls, state, commands and notification outbox.
- **Participants:** `IBookingFacade`, `BookingFacade`, `BookingsController`, `PaymentEventsHandler`.
- **Collaboration/creation:** API and internal REST handlers call facade methods; facade injects REST ports and coordinates the documented transaction boundaries.
- **Failure/edge cases:** quote unavailable, duplicate command, invalid state, and event replay return stable results without partial inventory effects.
- **Manual proof:** inspect facade ordering/compensation and confirm controllers contain no business workflow.

## Payment

### 9. Abstract Factory

- **Problem:** A payment method needs a compatible processor, validator and receipt formatter family.
- **Participants:** `IPaymentProviderFactory`, Card/PayPal/BankTransfer factories, `IPaymentProcessor`, `IPaymentValidator`, `IReceiptFormatter`.
- **Collaboration/creation:** A method-keyed factory registry is injected; Payment application requests a family and never switches on concrete SDK types.
- **Failure/edge cases:** unsupported method, incompatible family registration and provider validation failure return stable domain errors.
- **Manual proof:** inspect matching product families and confirm a simulated provider requires at most three classes plus one registration.

### 10. Adapter

- **Problem:** Simulated provider APIs have incompatible methods and error codes.
- **Participants:** `IPaymentGateway`, `CardSdkClient`, `CardGatewayAdapter`, `PayPalClient`, `PayPalGatewayAdapter`, bank adapter.
- **Collaboration/creation:** Abstract factory creates/receives an adapter implementing the domain port; adapter maps amount/currency/idempotency and provider errors.
- **Failure/edge cases:** timeout, duplicate provider reference, declined payment and malformed provider response are normalized.
- **Manual proof:** inspect adapter boundaries and confirm no provider type leaks through the port.

### 11. Strategy

- **Problem:** Discount and refund algorithms vary by promo/policy data.
- **Participants:** `IDiscountStrategy` implementations and `IRefundPolicy` implementations, selected by `DiscountCalculator`/`RefundService`.
- **Collaboration/creation:** DI registry maps configured policy keys to strategies; contexts invoke the selected algorithm with immutable money/time inputs.
- **Failure/edge cases:** negative result, expired policy, event too close for refund and unsupported currency are rejected.
- **Manual proof:** inspect strategy boundaries and selection; context must not contain algorithm switches for strategy internals.

### 12. Decorator

- **Problem:** Optional price modifiers have many combinations and must produce a breakdown.
- **Participants:** `IPriceCalculator`, `BasePriceCalculator`, `PriceCalculatorDecorator`, `EarlyBirdDiscountDecorator`, `PromoCodeDecorator`, `ServiceFeeDecorator`, `VatDecorator`, `PriceBreakdown`.
- **Collaboration/creation:** Application composes decorators per quote policy in a documented order; each wraps the prior calculator, applies one rule and appends one line.
- **Failure/edge cases:** no promo, expired early bird, discount exceeding subtotal, fee/VAT rounding and currency mismatch.
- **Manual proof:** inspect order-sensitive line items/total and confirm a modifier requires one decorator and composition registration.

## Notification & Reporting

### 13. Factory Method

- **Problem:** Notification orchestration should not know channel-specific construction/formatting.
- **Participants:** `NotificationCreator`, `EmailNotificationCreator`, `SmsNotificationCreator`, `PushNotificationCreator`, `INotification` products.
- **Collaboration/creation:** Preference resolver chooses an injected creator; creator's `CreateNotification` makes the product and shared `Send` flow dispatches it.
- **Failure/edge cases:** missing contact, disabled optional channel, provider failure and mandatory email failure are logged/retried without blocking projections.
- **Manual proof:** inspect product type/formatting and confirm a channel uses one creator/product and one registration.

### 14. Observer

- **Problem:** One incoming notification message drives independent notification, delivery-statistics and audit effects.
- **Participants:** `DomainEventPublisher`, `IEventSubscriber<T>`, `NotificationSubscriber`, `ReportingProjectionSubscriber`, `AuditLogSubscriber`.
- **Collaboration/creation:** The RabbitMQ notification handler converts a message to a local notification event, publisher invokes subscribers independently with per-subscriber error isolation; processed-message storage is the deduplication boundary.
- **Failure/edge cases:** one subscriber fails, duplicate event, subscriber registration/removal and ordering-sensitive projection updates.
- **Manual proof:** inspect subscriber isolation and processed-message deduplication so one failure or duplicate cannot duplicate effects.

### 15. Template Method

- **Problem:** CSV and PDF exports share loading/transformation and differ in formatting/writing.
- **Participants:** abstract `ReportExporter.Export` with `LoadData`, `Transform`, `Format`, `Write`, optional hooks; `CsvReportExporter`, `PdfReportExporter`, `ReportData`.
- **Collaboration/creation:** report endpoint selects an injected exporter by format; base method owns fixed ordering and cancellation/error handling.
- **Failure/edge cases:** empty report, invalid filter, writer failure, partial output and unsupported format must return a safe error/no misleading download.
- **Manual proof:** inspect fixed exporter call order and format-specific output/content types.

## Cross-cutting verification

Automated pattern testing is deferred with NFR-18. Manual review must identify a runtime call path for every pattern and reject marker-only classes or unused abstractions.
