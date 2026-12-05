# Notification & Reporting Service

## Boundary

Consumes only notification messages from the RabbitMQ queue, stores notification logs and preference/contact copies, sends simulated email (mandatory channel), optional SMS/push, and builds reports by calling Catalog, Booking and Payment through internal REST. It never blocks Booking and owns no source-of-truth user, booking or payment records. It is the sole RabbitMQ consumer and publishes no messages.

## HTTP contract

`GET/PUT /api/notifications/preferences` reads/updates the authenticated user's channel preferences. `GET /api/reports/sales?eventId=&from=&to=&format=pdf|csv` and `GET /api/reports/attendance?eventId=&format=pdf|csv` require organizer ownership or administrator scope. Validate time ranges, event scope and export format; return 202 only if an explicitly approved asynchronous export is introduced, otherwise 200 with a download and content type.

## Notification message handling

Consume `UserRegistered`, `EventCancelled`, `TicketIssued`, `BookingCancelled`, `PaymentFailed`, and `RefundCompleted`. Processed-message deduplication plus unique `(messageId, notificationType, recipientId)`/reminder keys prevents duplicates. A failure in one channel/subscriber is isolated: persist pending delivery, retry boundedly, dead-letter after exhaustion, and continue processing other subscribers and report work. Reports call internal REST endpoints for current data instead of consuming business events.

Email is mandatory when a valid address exists; SMS and push are simulated and preference-controlled. Booking confirmation, payment success/failure, ticket issue, cancellation, refund and a 24-hour reminder are required. A scheduler claims reminders by event time and idempotency key; timezone and exact scheduling policy are open.

**Derived addition (2026-12-05):** delivery is also recorded on a 4th, always-on in-app channel (never
preference-gated), with per-user read/unread state, surfaced via `GET /api/notifications/mine` and
related endpoints — see `docs/components/notification-reporting-service.md`. This is additive to the
boundary above, not a replacement for it; the source spec itself names only preferences and reports in
its HTTP contract.

## Projections and exports

Maintain event/ticket-type sales, paid/reversed revenue, tickets sold, tickets scanned and attendance ratio from REST-collected data. Reports expose generated-at/freshness metadata. Refunds/cancellations must reverse configured revenue metrics; the definition of revenue is an open decision. A report rebuild re-queries source services and must not resend notification messages.

- **Factory Method:** `NotificationCreator` creates Email/SMS/Push notification products.
- **Observer:** `DomainEventPublisher` invokes independent notification, reporting and audit subscribers, isolating failures.
- **Template Method:** `ReportExporter.Export()` fixes LoadData/Transform/Format/Write; CSV/PDF exporters override format/write.

## Data and verification

Entities: `NotificationPreferences`, `NotificationDeliveries`, `ReminderClaims`, `SalesProjection`, `AttendanceProjection`, `ProcessedNotificationMessages`. Test all message consumers, ten duplicate deliveries, provider outage with queued acceptance, restart drain <=60s, REST dependency failure, 24-hour duplicate prevention, report filters, CSV/PDF content, report refresh and platform-admin authorization.
