# Booking Service

## Boundary

Booking owns authoritative inventory, reservations, bookings, tickets, lifecycle/saga state, and a notification outbox. It is the only service allowed to decide whether a ticket or seat can be reserved. It does not query Catalog or Payment databases. It calls Catalog and Payment through protected internal REST endpoints; payment execution and the saga are synchronous REST operations guarded by idempotency keys and Polly.

## HTTP contract

| Method/route | Auth | Behavior |
|---|---|---|
| `POST /api/bookings` | active Attendee | Validate chain, atomically reserve, persist Reserved booking/expiry, request quote/payment; return booking ID, status, expiresAt, quote/payment state. |
| `POST /api/bookings/{id}/pay` | booking owner | Pay a Reserved booking through Payment REST with an idempotency key; transition to Paid/Issued or compensate on failure. |
| `GET /api/bookings/mine` | Attendee | Caller-owned paginated bookings. |
| `GET /api/bookings/{id}` | owner/admin | Booking, ticket/status/expiry/price summary. |
| `POST /api/bookings/{id}/cancel` | owner/admin | Valid state transition; emits cancellation and requests refund where policy requires. |
| `POST /api/tickets/{code}/scan` | authorized scanner/admin | Lock ticket row, reject non-issued/used/cancelled, mark Used once; reporting reads the result through internal REST. |

Proposed reserve request: `{eventId, items:[{ticketTypeId, quantity, seatIds[]}], promoCode, paymentMethod, idempotencyKey}`. No card data. Validation errors are 400; insufficient inventory, duplicate seat, duplicate command and invalid state are 409.

## Data and concurrency

`InventoryUnits`/`InventoryBuckets` hold event/ticket type, seat label where numbered, status, bookingId, expiresAt, version. `Bookings` hold user/event/status/paymentStatus/quote/expiry/total/currency/version. `BookingItems`, `Tickets` (unique QR, lifecycle, scannedAt), `SagaStates`, `NotificationOutbox`, and REST idempotency records are local. Add unique `(eventId, seatId)` active assignment constraint and unique QR/idempotency keys.

Reservation runs in one database transaction: lock candidate rows (`SELECT ... FOR UPDATE`) or use a version token with bounded retry; verify availability, assign all requested units, and create the Reserved booking atomically. If any item fails, roll back all. Booking calls Catalog REST for event/ticket validation and Payment REST for pricing; neither call changes the inventory transaction. Never trust catalog availability as authoritative. Expiry worker claims expired rows, locks them, releases only still-held units, transitions to Expired, and writes any required notification message. Test TTL one minute; production default ten minutes.

## Normal saga and failure paths

1. Chain validates published event, availability projection, active user, six-ticket-per-event limit and promo validity.
2. Reserve all inventory atomically.
3. Persist Reserved booking and expiry.
4. Call Payment quote over internal REST with a 1-second timeout, two retries for idempotent calls and the five-failure circuit breaker.
5. Persist the quote, then call Payment pay over REST with an idempotency key.
6. Payment returns success or failure; the Booking command is idempotent by booking/payment key.
7. Success transitions Reserved -> Paid -> Issued, creates unique QR tickets and writes a `TicketIssued` notification message.
8. Failure releases inventory within the two-second source target, marks the booking failed/cancelled, writes `PaymentFailed` notification, and calls refund REST only when a payment existed.
9. Expiry performs the same release without attempting payment.

```mermaid
sequenceDiagram
  participant B as Booking
  participant P as Payment
  participant Q as RabbitMQ
  B->>B: validate chain
  B->>B: lock and reserve
  B->>P: quote REST with Polly
  P-->>B: quote
  B->>P: pay REST + idempotency key
  P-->>B: completed/failed
  alt completed
    B->>B: Paid -> Issued; QR tickets
    B->>Q: TicketIssued notification (outbox)
  else failed
    B->>B: release units; Cancelled/failed
    B->>Q: PaymentFailed/BookingCancelled notification (outbox)
  end
```

Payment failure, process restart, duplicate REST commands and retry after timeout must be safe. Invalid transitions are rejected by State, not silently coerced. Notification delivery is decoupled from the booking transaction through the local outbox.

## Patterns

- **State:** `IBookingState` with Reserved/Paid/Issued/Used/Expired/Cancelled/Refunded states; tests define every legal/illegal transition.
- **Command:** reserve/confirm/cancel/issue commands implement `Execute`/`Undo`; invoker history provides auditable compensation, but Undo is itself idempotent.
- **Chain of Responsibility:** PublishedEvent, Availability, UserStatus, PerUserLimit, PromoCode handlers are composed in the root and return precise failures.
- **Facade:** `BookingFacade` exposes Reserve/Cancel/Scan/ConfirmPayment and hides chain, quote port, inventory, state, commands and outbox.

## Verification

Required tests include 200 parallel reservations with 50 units and zero oversell/duplicate seats, duplicate payment idempotency requests, expiry <=30 seconds after test TTL, inventory release within 2 seconds after payment failure, notification delivery p95 <=5s, REST timeout/retry/circuit behavior, notification queue restart recovery, cancellation/refund, scan duplicate rejection, NFR-03 latency, and architecture rules.
