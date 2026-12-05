# Booking Service

> **Status:** Phase 4 vertical slice implemented — reservation, atomic inventory hold, Payment-orchestrated saga, QR ticket issuance, cancellation/refund, ticket scan, reservation-expiry worker, and the four required design patterns (State, Command, Chain of Responsibility, Facade). Update this document in the same change set as every further Booking implementation change.

## Authoritative specification

See [Booking implementation specification](../implementation/08-booking-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md), and [design patterns](../implementation/17-design-patterns.md).

## Architecture and ownership

`src/Services/Booking/` follows the same hexagonal layering as Catalog & Identity and Payment:

- `Domain` — no framework references. `Inventory/InventoryBucket`, `Bookings/{BookingOrder, BookingItem, Ticket, BookingStatus, TicketStatus, BookingState}`, `Bookings/Validation/{ReservationContext, ReservationValidationHandler}`.
- `Application` — `Abstractions` (ports: `IBookingRepository`, `IInventoryRepository`, `ICatalogEventClient`, `ICatalogUserClient`, `IPaymentClient`, `INotificationOutboxWriter`, `IQrCodeGenerator`, `IReservationConfiguration`, `IUnitOfWork`, `IClock`), `Bookings/Saga` (Command pattern steps), `Bookings/BookingFacade.cs` (Facade), `Common/ApplicationExceptions.cs`.
- `Infrastructure` — EF Core (`BookingDbContext`, `EfBookingRepository`, `EfInventoryRepository`, `EfUnitOfWork`), internal REST clients (`CatalogEventClient`, `CatalogUserClient`, `PaymentClient`, all registered via the shared `AddInternalRestClient` — correlation propagation, service credentials, Polly: 1s timeout / 2 retries / breaker after 5 failures), RabbitMQ notification outbox writer + publisher, `GuidQrCodeGenerator`, `ReservationExpiryWorker`.
- `Api` — `BookingsController`, `TicketsController`, `BookingExceptionMiddleware`, forwarded-identity authentication (via the shared `EventBooking.BuildingBlocks.Observability.ForwardedIdentityAuthenticationHandler`), composition root.

The aggregate root is named `BookingOrder`, not `Booking`, because the service's own root namespace is `EventBooking.Booking` — a type named `Booking` referenced unqualified from any `EventBooking.Booking.*` namespace produces `CS0118` ("is a namespace but is used like a type"); the same issue was hit and fixed in Payment (`PaymentTransaction`). Named proactively here to avoid repeating the fix.

### Caller identity

The Gateway validates the session cookie against Catalog's `POST /api/internal/sessions/validate` and forwards trusted `X-Authenticated-User-Id`/`X-Authenticated-User-Role`/`X-Authenticated-User-Status` headers (see `docs/components/api-gateway.md`). `ForwardedIdentityAuthenticationHandler` (shared in `BuildingBlocks.Observability` so Payment and Notification & Reporting can reuse it) turns those headers into a `ClaimsPrincipal`; it does **not** re-validate the session itself — the deployed Compose network means only the Gateway can reach Booking, so header presence is the trust boundary. Booking still independently rechecks ownership (`booking.UserId == CallerUserId`) and role (`TicketsController` requires `Organizer` or `Administrator`) per CLAUDE.md "Gateway authentication does not replace service-level authorization".

### Lazy inventory-bucket seeding (derived decision)

There is no event-driven channel for ticket-type creation (RabbitMQ is notification-only; Catalog→Booking has no REST push direction), so `InventoryBucket` rows are get-or-created lazily, in `BookingFacade.ReserveAsync`, from Catalog's REST-exposed `TicketType.Quantity` the first time a reservation is attempted against that ticket type. This is a derived/proposed decision, not source-defined; numbered-seat inventory is deferred (general-admission buckets only in this slice).

The lazy seed is itself a read-then-insert: under concurrent first-touch demand against a ticket type with no bucket row yet, more than one request can race to insert the same `(EventId, TicketTypeId)` row, and the loser hit Postgres's unique-constraint violation (`23505`) directly rather than EF's own concurrency-token check (there is no row to version yet). Found by H6's 200-way concurrency load test (2026-12-03); fixed in `EfUnitOfWork.SaveChangesAsync` by reclassifying that specific Postgres error the same way as a real concurrency conflict, so `BookingFacade`'s existing bounded-retry loop re-reads the now-existing row instead of surfacing a raw `500`.

### Refund-policy division of responsibility

Per [16-open-questions-and-assumptions.md](../implementation/16-open-questions-and-assumptions.md): Payment owns refund *execution*, Booking chooses the refund *policy* from event timing. `BookingFacade.ResolveRefundPolicyAsync` uses Catalog's `CatalogEventDto.StartsAt` with hardcoded thresholds — **proposed defaults, not approved**: ≥7 days before the event → `Full`; ≥1 day → `Partial`; otherwise → `None`. Payment's own `IRefundPolicy` strategies compute the resulting amount.

### Expiry-as-cancellation notification mapping (derived decision)

CLAUDE.md's fixed notification-message list for Booking is `TicketIssued`/`BookingCancelled`/`PaymentFailed`/`RefundCompleted` — there is no dedicated "reservation expired" message type. `ReservationExpiryWorker` maps expiry onto `BookingCancelled` with `Reason: "reservation_expired"` and `RefundRequired: false`. Documented here as a derived decision rather than silently invented.

## Entity definitions

| Entity | Table | Key fields |
|---|---|---|
| `InventoryBucket` | `inventory_buckets` | `EventId`, `TicketTypeId` (unique together), `TotalQuantity`, `HeldQuantity`, `SoldQuantity`, `Version` (EF concurrency token — optimistic lock on `Hold`/`ReleaseHeld`/`ConfirmHold`/`ReleaseSold`) |
| `BookingOrder` | `bookings` | `Id`, `UserId`, `EventId`, `Status` (`Reserved`/`Paid`/`Issued`/`Used`/`Expired`/`Cancelled`/`Refunded`), `PaymentStatus`, `QuoteId`, `PaymentId`, `Total` (complex `Money`, nullable), `ExpiresAt`, `Version` (concurrency token), `PromoCode` (nullable, max 64 chars — set once at `CreateReserved`, read back by `ConfirmPaymentAsync` when building the Payment quote request; migration `AddPromoCodeToBooking`, 2026-12-03) |
| `BookingItem` | `booking_items` | `Id`, `BookingId` (FK, fixed up by `BookingOrder.CreateReserved` once the booking's own `Id` is generated — items are built before the booking exists), `TicketTypeId`, `Quantity`, `UnitPrice` (complex `Money`) |
| `Ticket` | `tickets` | `Id`, `BookingId` (FK), `TicketTypeId`, `QrCode` (unique index — real relational row, not JSON, because `POST /api/tickets/{code}/scan` must look the ticket up directly across all bookings), `Status` (`Issued`/`Used`/`Cancelled`), `IssuedAt`, `ScannedAt` |
| `NotificationOutboxRow` | `notification_outbox` | Same shape as Catalog & Identity's outbox (`MessageType`, `Version`, `PayloadJson`, `PublishedAt`, `Attempts`, `LastError`) |

`BookingItem`/`Ticket` are real EF child tables (not JSON columns, unlike Payment's `Quote.Lines`/`Breakdown`) because `Ticket` needs direct cross-booking lookup by `QrCode`.

## API endpoint reference

All routes below sit behind the Gateway at `/api/bookings/*` and `/api/tickets/*` (already proxied in `src/Gateway/ApiGateway/appsettings.json`); callers authenticate via the Gateway-forwarded identity headers.

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `POST /api/bookings` | Any authenticated user | `{ eventId, items: [{ ticketTypeId, quantity }], promoCode? }` | `200 { bookingId, status, expiresAt }` | `400` malformed/invalid/exhausted promo code (checked synchronously against Payment before the booking is created — fixed 2026-12-05, see Runtime status log) / event not published / unknown ticket type for event; `404` event or user not found; `409` insufficient availability or per-user limit exceeded (CLAUDE.md "validation errors are 400; insufficient inventory... are 409") |
| `POST /api/bookings/{id}/pay` | Owner only | `{ providerFamily, providerToken, idempotencyKey }` | `200 { bookingId, status, failureReasonCode? }` (`failureReasonCode` present and status `Cancelled` on a declined charge) | `403` not the owner; `404` booking not found; `409` booking not `Reserved`, the hold already expired, **or the event was cancelled after reservation** (fixed 2026-12-05 — the booking is released and the payment attempt rejected instead of being allowed to reach `Issued`); `400` a genuine Payment validation failure (e.g. a promo code that became invalid between reservation and payment); `503` Payment unavailable (quote/charge REST failure) |
| `GET /api/bookings/mine` | Any authenticated user | query `page`, `pageSize` | `200 [{ bookingId, eventId, status, total?, currency?, expiresAt }]` | — |
| `GET /api/bookings/{id}` | Owner or Administrator | — | `200` full detail incl. tickets | `403` not owner/admin; `404` not found |
| `POST /api/bookings/{id}/cancel` | Owner or Administrator | `{ reason }` | `200 { bookingId, status }` | `403` not owner/admin; `404` not found; `409` booking not `Reserved`/`Issued` |
| `POST /api/tickets/{code}/scan` | `Organizer` or `Administrator` role | — | `200 { ticketId, bookingId, status }` | `403` wrong role; `404` ticket not found; `409` ticket already used/cancelled (scan succeeds only once, CLAUDE.md) |
| `GET /health` | none | — | liveness only | — |
| `GET /ready` | none | — | readiness: `postgres` (`BookingDbContext.Database.CanConnectAsync`), `rabbitmq` (short-lived connection open/close). `200` only if both succeed; `503` otherwise. | — |

| `GET /api/internal/bookings/{id}` | protected by `ServiceCredentials:Inbound` | — | `200 { bookingId, userId, eventId, status }` | `404` not found |
| `POST /api/internal/events/{eventId}/cancel-bookings` | protected by `ServiceCredentials:Inbound` | `{ reason }` | `204` | — (naturally idempotent: only acts on bookings still `Reserved`/`Issued`, so a retried call is a no-op) |

`GET /api/internal/bookings/{id}` was added so Notification & Reporting can resolve a booking's owning user — the Booking-originated notification payloads (`TicketIssued`/`BookingCancelled`/`PaymentFailed`/`RefundCompleted`) carry a `BookingId` but no `UserId` or recipient contact, so the consumer needs this lookup before it can call Catalog's `GET /api/internal/users/{id}` for the email address.

`POST /api/internal/events/{eventId}/cancel-bookings` (added 2026-12-05, docs/full-functional-test.md defect #2 fix) is called by Notification & Reporting's `EventCancelled` consumer — Catalog itself never calls Booking directly, and this is the one channel N&R already has into Booking. It cancels every still-active (`Reserved`/`Issued`) booking for the event via `BookingFacade.CancelAllForEventAsync`, which reuses the same release/refund/notify logic as a self-service cancellation (`BookingFacade.CancelAndRefundAsync`, extracted from `CancelAsync`) with a fixed `"Full"` refund policy (organizer-cancelled, not the customer's choice) instead of the time-based policy a self-service cancellation uses. `BookingOrder.Cancel()` already cascades to `Ticket.Cancel()`, which is what makes a separate scan-time event-status check unnecessary — `Ticket.Scan` already rejects anything that isn't `Issued`. These two internal endpoints are Booking's only internal-REST *callee* surface; it otherwise only calls out to Catalog and Payment.

`POST /api/internal/payments/promo-codes/validate` is a new Payment-side internal endpoint `PaymentClient.ValidatePromoCodeAsync` calls from `BookingFacade.TryReserveAsync` (see `docs/components/payment-service.md`), reusing the lookup+validity check Payment's own quote step already applies.

Booking also now publishes a `TicketScanned` notification message on a successful scan (`BookingFacade.ScanTicketAsync`) — see `docs/implementation/04-shared-contracts-and-messaging.md`.

## Important services and collaborators

- **`BookingFacade`** (Facade pattern) — the sole entry point for controllers: `ReserveAsync`, `ConfirmPaymentAsync`, `CancelAsync`, `ScanTicketAsync`, plus read-only `GetDetailAsync`/`GetMineAsync`. Hides the Chain of Responsibility, inventory locking, the booking State machine, the Command-pattern saga invoker, and the notification outbox behind those four saga operations.
- **State** — `IBookingState`/`BookingStateRegistry`: seven concrete states, each declaring which transitions are legal; `BookingOrder` never inspects `Status` directly to decide legality, it always asks the registry.
- **Command** — `IBookingSagaCommand`/`BookingCommandInvoker`: `QuoteCommand` → `ChargeCommand` → (`IssueTicketsCommand` | `ReleaseInventoryCommand`). The invoker keeps an execution history and compensates (reverse-order `UndoAsync`) only on an *unexpected* exception; the normal success/decline saga branch is decided explicitly by the Facade from each step's result, not by throwing.
- **Chain of Responsibility** — `ReservationValidationHandler`: `PublishedEventHandler` → `AvailabilityHandler` → `UserStatusHandler` → `PerUserLimitHandler` → `PromoCodeHandler`, fixed order per spec. Lives in `Domain` (no I/O); the Application layer fetches everything the chain needs up front.
- **`ReservationExpiryWorker`** (`BackgroundService`, 5s poll) — claims `Reserved` bookings past `ExpiresAt`, releases only their held inventory, transitions to `Expired`, enqueues a `BookingCancelled` notification. Keeps well inside the "release within 30 seconds of TTL" quality gate even at the 10-minute default hold.
- **`RabbitMqNotificationOutboxPublisher`** — same outbox-drain pattern as Catalog & Identity: durable messages, publisher confirms, bounded attempts, no DLX configured yet (documented gap, shared with Catalog).
- **`CatalogEventClient`/`CatalogUserClient`/`PaymentClient`** — internal REST via `AddInternalRestClient` (correlation ID propagation, service-credential header, Polly: 1s timeout, 2 retries, breaker after 5 consecutive failures). Retries are now scoped to retry-safe calls only (fixed 2026-12-03): GET calls (`CatalogEventClient`/`CatalogUserClient`) retry automatically; `PaymentClient.ChargeAsync`/`RefundAsync` (the only non-idempotent-by-default POSTs this service makes) attach `Idempotency-Key` so the shared resilience handler knows it is safe to retry them. `PaymentClient.QuoteAsync` has no idempotency key and is deliberately never retried. The shared breaker/retry predicate in `BuildingBlocks.Observability.InternalRestClientExtensions` was fixed 2026-12-03 (H6 failure injection against a stopped `payment-api`): a 1-second `HttpClient` timeout against an unreachable dependency actually throws `TaskCanceledException`, not the `TimeoutRejectedException` the predicate originally matched, so a hung dependency was silently never counted toward the breaker. With the predicate corrected, measured behavior against a stopped dependency: each of the first 5 calls fails clearly in ~1.2s (NFR-13 target: within 5s), the 6th fails in ~190ms via `BrokenCircuitException` (target: within 200ms once open), and a normal call succeeds again once the dependency returns and `BreakDuration` (30s) elapses.
- **`EfUnitOfWork`** — besides translating `DbUpdateConcurrencyException` into the Application-level `ConcurrencyConflictException`, it corrects a default EF Core change-tracking misclassification: a brand-new `Ticket` added to an already-tracked `BookingOrder.Tickets` collection (the booking was loaded via `GetByIdAsync`, not `Add()`) gets tracked as `Modified` rather than `Added`, because `Ticket.Id` is a client-assigned, non-default `Guid` by the time EF's change tracker first sees it through navigation fixup. The resulting `UPDATE` matches zero rows (nothing to update) and EF reports that as a concurrency conflict even though nothing actually conflicted. `SaveChangesAsync` detects this (a `Ticket` entry in `Modified` state with its immutable `QrCode` property flagged as changed — a real `Scan()` update only ever changes `Status`/`ScannedAt`) and reclassifies it as `Added` before saving. It also reclassifies a Postgres unique-violation (`23505`) against `inventory_buckets` the same way, for the lazy-seed race described above. `ClearTracking()` (`ChangeTracker.Clear()`) backs `BookingFacade`'s bounded-retry loops (raised from 3 to 20 attempts with jittered backoff, 2026-12-03 — see Known gaps) in both `ReserveAsync` and `ConfirmPaymentAsync` so a retry after a genuine concurrency loss re-reads fresh rows instead of EF's identity resolution handing back the same stale tracked instances.

## Configuration

| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:BookingDb` | Npgsql connection string | injected by Compose |
| `Reservation:DefaultHoldMinutes` | Reservation hold TTL | 10 |
| `Reservation:MaxTicketsPerUserPerEvent` | Per-user per-event ticket cap | 6 |
| `RabbitMq:HostName`/`UserName`/`Password`/`QueueName` | Notification outbox publisher | injected by Compose; queue `platform.notifications.v1` |
| `ServiceCredentials:Inbound` | Shared secret Booking requires from internal callers (Notification & Reporting, calling `GET /api/internal/bookings/{id}` and `POST /api/internal/events/{eventId}/cancel-bookings`) | injected by Compose |
| `ServiceCredentials:CatalogBaseUrl`/`PaymentBaseUrl` | Internal REST destinations | `http://catalog-identity-api:8080` / `http://payment-api:8080` (Compose) |

## Requirement coverage

Implements, in this slice: FR-level reservation/saga behavior described in 08-booking-service.md steps 1–9 (validate → hold → Reserved → quote → charge → Paid/issue or release/compensate → Cancelled/refund path → scan-once tickets); the `Reserved`/`Paid`/`Issued`/`Used`/`Expired`/`Cancelled`/`Refunded` state machine with invalid-transition rejection; the 6-ticket-per-user-per-event default and 10-minute hold default (NFR money/consistency rules); zero-oversell optimistic concurrency via `InventoryBucket.Version`; correlation-ID propagation on every outbound REST call and notification message; the State/Command/Chain of Responsibility/Facade design patterns as real runtime behavior (17-design-patterns.md).

## Known gaps / deferred verification

- ~~Concurrency load test not executed~~ — run 2026-12-03 (H6): 200 concurrent reservation requests against a fresh 50-quantity ticket type. First run (3-attempt retry, default `shared_buffers`/`max_connections=100` Postgres) surfaced two real bugs rather than a clean pass: Postgres connection-slot exhaustion (`53300`) under 200-way concurrent EF Core usage, and the lazy inventory-bucket-seed race described above — both produced raw `500`s instead of clean `409`s (`200`/`409`/`500` counts: `15`/`140`/`45`). Fixed by raising Postgres's `max_connections` to `300` (`deploy/docker-compose.yml`), raising `BookingFacade`'s bounded retry from 3 to 20 attempts with jittered backoff, and reclassifying the seed-race's unique-violation in `EfUnitOfWork`. Re-run twice after the fixes: exactly `50` successes, `150` clean `409`s, zero `500`s, zero oversell — both times, confirming the result is stable, not a lucky run.
- **Numbered seating** is not implemented — only general-admission `InventoryBucket` quantities.
- ~~No RabbitMQ dead-letter exchange~~ — fixed 2026-12-03: `RabbitMqTopology.DeclareAsync` (shared by every producer/consumer against this queue) configures `platform.notifications.v1` with `x-dead-letter-exchange` pointing at a durable `platform.notifications.v1.dlx`/`.dlq` pair. Outbox rows exhausted *before* ever reaching the broker (10 publish attempts) are a separate, still-unavoidable outbox-level dead letter — `LastError` recorded, left unpublished.
- ~~No readiness-tagged health checks~~ — fixed 2026-12-03: `/ready` now runs `PostgresHealthCheck`/`RabbitMqHealthCheck` (`Infrastructure/Health/`).
- **Refund-policy thresholds** (7-day/1-day) are a proposed default, not an approved decision — flagged for confirmation if a stricter policy is required.
- **`GET /api/bookings/{id}` and `GET /api/bookings/mine`** are not part of the spec's named Facade operations (Reserve/Cancel/Scan/ConfirmPayment); added to the same `BookingFacade` as read-only convenience methods rather than a second entry point, since they share the same repository dependency.
- ~~Every Payment quote was charged/displayed in EUR regardless of the event's real currency~~ — fixed
  2026-12-03 (browser-verification follow-up): `BookingFacade.cs` hardcoded `DefaultCurrency = "EUR"`
  and passed it to every quote, ignoring the currency actually stored on each `BookingItem.UnitPrice`
  (correctly copied from Catalog's `TicketType.Price` at reservation time). `QuoteCommand` now derives
  the quote currency from the booking's own items instead, throwing a `409 conflict` if a booking
  somehow ended up with items in more than one currency (defensive — no invariant anywhere currently
  stops an event's ticket types from having different currencies; that gap was deliberately left open,
  see the note below). Payment's own `Pricing:Currency` config default ("EUR") remains unread by the
  pricing path — orphaned config, not the source of this bug, left as-is.
- **No invariant stops an event's ticket types from using different currencies.** `TicketType.Create`,
  `EventBuilder.Build`, and `CreateEventHandler` never cross-check currency between ticket types of the
  same event. The fix above makes Booking fail loudly (409) instead of silently mis-billing if this
  ever happens, but the real fix (rejecting mixed-currency ticket types at event creation, in Catalog)
  was deliberately deferred — flagged for a future slice, not done here.
- ~~A reservation's `promoCode` was validated at reservation time, then discarded~~ — fixed 2026-12-03: `ConfirmPaymentAsync` hardcoded `promoCode: null` when building the Payment quote request, so a code the Chain of Responsibility's `PromoCodeHandler` had just validated at reservation time never actually affected the charged price. `BookingOrder` now persists `PromoCode` (set once at `CreateReserved`) and `ConfirmPaymentAsync` reads it back. Found while live-verifying Payment's new promo-codes API (`docs/components/payment-service.md`) — see that doc's 2026-12-03 entry for the end-to-end measured result.
- **`NumberedSeats` admission mode is rejected at event creation** (Catalog's `CreateEventHandler`, 2026-12-03) rather than implemented — Booking still only has general-admission `InventoryBucket` quantities; numbered-seat inventory remains deferred per the roadmap. See `docs/components/catalog-identity-service.md`'s matching entry.
- ~~A reservation on a cancelled event could still be paid to `Issued`~~ — fixed 2026-12-05 (docs/full-functional-test.md defect #1): `TryConfirmPaymentAsync` now re-checks the event's Published status with Catalog before ever calling Payment; a cancelled/missing event releases the booking (`ReleaseInventoryCommand`, reason `event_cancelled`) and rejects with `409` instead of reaching `Issued`.
- ~~Cancelling an event left its already-issued tickets valid, with no refund~~ — fixed 2026-12-05 (defect #2): see the new `POST /api/internal/events/{eventId}/cancel-bookings` entry above.
- ~~A nonexistent/exhausted promo code was accepted at reservation, producing a booking that could never be paid~~ — fixed 2026-12-05 (defect #3): `TryReserveAsync` now validates the code against Payment up front; `QuoteCommand` also no longer mislabels a genuine Payment `400` as a `503` dependency outage.
- ~~`AvailabilityHandler`'s capacity error named the ticket type by its raw GUID~~ — fixed 2026-12-05 (minor issue #6): `ReservationContext.TicketTypeNamesById` is now populated from the same Catalog ticket-type data already fetched at reservation time.
- ~~`GET /api/bookings/mine` showed only the booking ID, no event name~~ — fixed 2026-12-05 (minor issue #4): `BookingSummaryDto.EventTitle` resolves each distinct event's title once per page via `ICatalogEventClient` (now also exposes `Title`).
- Automated test coverage is out of scope per project-phase decision; no test project exists.

## Runtime status and update log

- 2026-12-05 — Fixed four defects and two minor issues found by a full manual functional-test pass
  (`docs/full-functional-test.md`), covered above under Known gaps and the endpoint table: payment on a
  cancelled event's reservation (#1), event-cancellation not cascading into Booking (#2, new internal
  endpoint + a Booking-side cascade reused from `CancelAsync`), a bad promo code producing a
  permanently-unpayable booking (#3, validated against Payment at reservation time), and the ticket-type
  GUID in capacity errors / missing event title in `GET /api/bookings/mine` (minor issues #6/#4). Also
  added the `TicketScanned` notification message (see `docs/implementation/04-shared-contracts-and-messaging.md`)
  so Notification & Reporting can finally count scans. Live-verified against the running Compose stack:
  cancelling an event with a Reserved booking against it now 409s on payment attempt; cancelling an
  event with an Issued/paid booking refunds it (`Issued` -> `Refunded`, ticket `Issued` -> `Cancelled`)
  and a subsequent scan of that ticket is rejected (`409`); reserving with a nonexistent promo code now
  400s immediately instead of creating a stuck `Reserved` booking; scanning a ticket now increments the
  attendance report's `TicketsScanned`.
- 2026-12-03 — Browser-verification follow-up: fixed the hardcoded-EUR currency bug in
  `QuoteCommand`/`BookingFacade` (see Known gaps above). Live-verified: created a GBP-priced event,
  reserved and paid for a ticket, and confirmed `GET /api/bookings/{id}` now returns `"currency":"GBP"`
  instead of the previous hardcoded `"EUR"`.
- 2026-12-03 — Backend-frontend coverage gap fix: `BookingOrder.PromoCode` added (EF migration `AddPromoCodeToBooking`) and wired from `CreateReserved` through `ConfirmPaymentAsync`'s quote-building step, fixing the discard-after-validation bug above. Live-verified: reserving with a 10%-off `Percentage` promo code and paying now charges 9.00 instead of 10.00 on a 10.00 base — previously the discount was silently never applied despite the reservation accepting the code without error.
- 2026-12-03 — Phase 10 (Hardening) H6 manual verification pass against the live Compose stack. Oversell/concurrency gate: found and fixed a Postgres connection-pool-exhaustion bug and an inventory-bucket-seed race (both detailed above); re-verified at exactly 50/50 successes with zero oversell across two runs. Failure-injection/resilience gate: found and fixed the shared internal-REST client's circuit breaker never counting a dependency timeout as a failure (`TaskCanceledException` vs. `TimeoutRejectedException`, detailed above); re-verified clear failure at ~1.2s, fast failure at ~190ms once open, and successful recovery once the dependency returned. Correlation-traceability gate: found and fixed correlation IDs never actually appearing in any service's console log line despite `CorrelationIdMiddleware`'s logger scope (the default console formatter wasn't configured to print scopes, and the scope value was a bare `Dictionary` whose `ToString()` prints its type name, not its contents) — see `BuildingBlocks.Observability.ServiceObservabilityExtensions.AddServiceObservabilityLogging` and `CorrelationIdMiddleware`; re-verified the same correlation ID now greppable across the Gateway's, Booking's, and Catalog's log lines for one reservation request.
- 2026-12-02 — Fixed a `ConfirmPaymentAsync` bug found while smoke-testing the frontend's booking flow end-to-end: every payment attempt's ticket-issuance step failed with a false `409 "The booking or its inventory was modified concurrently"`, even on a freshly-reserved booking's very first pay attempt. Root cause: EF Core's default change-tracking rule for a new `Ticket` discovered only via navigation fixup from an already-tracked `BookingOrder` (see `EfUnitOfWork` above). Fix: reclassify the phantom `Modified` entries as `Added` before `SaveChangesAsync`; also added a bounded-retry wrapper (mirroring `ReserveAsync`'s existing one) around `ConfirmPaymentAsync` plus `IUnitOfWork.ClearTracking()` for genuine concurrency losses against the shared `InventoryBucket` row. Verified manually against the live Compose stack: reserve → pay now reliably reaches `Issued` with unique QR tickets; repeat-pay on an already-`Issued` booking short-circuits without re-charging (idempotency preserved).
