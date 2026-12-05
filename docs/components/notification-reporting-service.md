# Notification & Reporting Service

> **Status:** Phase 4 vertical slice implemented — RabbitMQ consumer with processed-message dedup, simulated email/SMS/push delivery, channel preferences, incremental sales/attendance projections, CSV/PDF report export, and the three required design patterns (Factory Method, Observer, Template Method). Update this document in the same change set as every further Notification & Reporting implementation change.

## Authoritative specification

See [Notification & Reporting implementation specification](../implementation/10-notification-reporting-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md), and [design patterns](../implementation/17-design-patterns.md).

## Architecture and ownership

`src/Services/NotificationReporting/` follows the same hexagonal layering as the other services:

- `Domain` — `Notifications/{NotificationChannel, NotificationContent, NotificationProduct, NotificationCreator, NotificationPreferences, NotificationDelivery, ProcessedNotificationMessage}`, `Reporting/{SalesProjection, AttendanceProjection}`. No framework references.
- `Application` — `Abstractions` (ports), `Events` (`INotificationEventSubscriber`, `NotificationEventPublisher`, `NotificationSendingSubscriber`, `ReportingSubscriber`, `AuditSubscriber`, `NotificationMessageProcessor`), `Preferences` (use cases), `Reporting` (query handlers, `Export/{ReportExporter, CsvReportExporter, PdfReportExporter}`).
- `Infrastructure` — EF Core (`NotificationDbContext` + repositories), `RabbitMqNotificationConsumer` (the platform's sole RabbitMQ consumer), `SimulatedNotificationSender`, internal REST clients (`CatalogUserClient`, `CatalogEventClient`, `BookingLookupClient`).
- `Api` — `PreferencesController`, `ReportsController`, `NotificationsController` (in-app inbox, added 2026-12-05), `NotificationExceptionMiddleware`, forwarded-identity authentication (shared `BuildingBlocks.Observability.ForwardedIdentityAuthenticationHandler`), composition root.

### Recipient resolution for Booking-originated messages

`TicketIssuedPayload`/`BookingCancelledPayload`/`PaymentFailedPayload`/`RefundCompletedPayload` carry a `BookingId` but no `UserId` or contact address. `NotificationSendingSubscriber` resolves the recipient via `IBookingLookupClient.GetBookingAsync` (calling Booking's new `GET /api/internal/bookings/{id}` — added specifically for this) to get the `UserId`, then `ICatalogUserClient.GetUserAsync` for the email address if no local preferences row exists yet. `UserRegisteredPayload` needs no such hop — it already carries `Email`/`DisplayName` directly.

### Consumption and dedup

`RabbitMqNotificationConsumer` is the platform's only RabbitMQ consumer (CLAUDE.md). For each delivered message it deserializes the envelope, dispatches by `MessageType` into the concrete payload record, and calls `NotificationMessageProcessor.ProcessAsync`, which: (1) checks `IProcessedMessageStore.IsProcessedAsync` — a duplicate returns immediately and is acked without reprocessing (CLAUDE.md "duplicate delivery must be harmless"); (2) fans the payload out to every `INotificationEventSubscriber` via `NotificationEventPublisher` (Observer), isolating each subscriber's exception so one failing channel/projection never blocks the others; (3) marks the message processed and calls `IUnitOfWork.SaveChangesAsync` once, committing every subscriber's EF-tracked side effect and the dedup row together. The broker message is acked only after that commit succeeds; an exception anywhere nacks without requeue. `RabbitMqTopology.DeclareAsync` configures the main queue's `x-dead-letter-exchange`, so a nacked-without-requeue message lands in `platform.notifications.v1.dlq` rather than being dropped — replay is manual via the RabbitMQ management UI/`rabbitmqadmin`.

### `EventCancelled` fan-out to attendees (still a documented gap) and the new Booking cascade

`EventCancelledPayload` still carries no list of affected ticket holders, so `NotificationSendingSubscriber.HandleEventCancelledAsync` remains an Observer default no-op for per-attendee *email* fan-out — only `AuditSubscriber` logs the message for that purpose.

Added 2026-12-05 (docs/full-functional-test.md defect #2 fix): a new `BookingCascadeSubscriber` also handles `EventCancelled` and calls `IBookingLookupClient.CancelBookingsForEventAsync` → Booking's new `POST /api/internal/events/{eventId}/cancel-bookings`, so every still-active booking for the cancelled event is actually cancelled and refunded, not just logged. This is a business-state-changing REST call made from a notification subscriber, not a notification send — deliberately isolated in its own subscriber so a failure here (e.g. Booking unreachable) never blocks `NotificationSendingSubscriber`'s or `ReportingSubscriber`'s handling of the same message (`NotificationEventPublisher`'s per-subscriber failure isolation).

### In-app notification inbox (derived requirement, added 2026-12-05)

The source spec (`10-notification-reporting-service.md`'s HTTP contract) only names preferences and
reports — an in-app notification history was not source-defined. It is implemented as a **4th, always-on
channel**, `NotificationChannel.InApp`, reusing the existing Factory Method/Observer pipeline rather than
a parallel mechanism: `NotificationSendingSubscriber.SendToAsync` now also calls `SendChannelAsync` for
`InApp` unconditionally (like `Email`, never gated by `NotificationPreferences` — a user cannot opt out
of their own in-app history), through a new `InAppNotificationCreator`/`InAppNotificationProduct` pair.
`SimulatedNotificationSender` treats it exactly like the other three (logs and always succeeds — there is
no real "send," just a DB write). `NotificationDelivery` was extended with `Subject`, `Body` (populated
for every channel, not just `InApp`, since the content is already in scope at the one call site that
builds a delivery row), `IsRead`, and `ReadAt` (meaningful only for `InApp` rows). `EventCancelled` still
produces no in-app entry directly (no attendee list — same gap as the email fan-out above), but the
Booking cascade above means affected attendees already get a "Your booking was cancelled" `InApp` entry
via the per-booking `BookingCancelled` message.

Confirmed with the user: a read notification stays in the list, dimmed, as permanent history rather than
disappearing; opening the inbox page auto-marks everything currently shown as read
(`POST /api/notifications/mine/mark-all-read`). `POST /api/notifications/{id}/read` (single-item) also
exists for completeness even though the frontend only calls the bulk endpoint.

### Sales/attendance projection gaps

`SalesProjection`/`AttendanceProjection` are both updated incrementally from `TicketIssued`, by `ReportingSubscriber`. Two gaps fixed 2026-12-05 (docs/full-functional-test.md minor issue #1 and defect #4):
- **Revenue and ticket-type names**: resolved at report-*build* time from Catalog (`GetSalesReportHandler` now maps `SalesProjection.TicketTypeId` against the event's `TicketTypes` already returned by `ICatalogEventClient.GetEventAsync`) rather than stored on the projection — no payload or schema change needed.
- **Sales count no longer double-counts a cancelled/refunded booking as sold**: `BookingCancelledPayload` now carries `Items: TicketLineItem[]`; `ReportingSubscriber.HandleBookingCancelledAsync` decrements `SalesProjection.TicketsSold` per line, but only when `RefundRequired` is true (an Issued booking becoming Cancelled) — a bare `Reserved -> Cancelled` transition never incremented the count in the first place, so it must not decrement it either.
- **`TicketsScanned` now increments**: Booking publishes a new `TicketScanned` message on a successful scan (see `docs/implementation/04-shared-contracts-and-messaging.md`); `ReportingSubscriber.HandleTicketScannedAsync` calls the new `AttendanceProjection.ApplyTicketScanned`.

## Entity definitions

| Entity | Table | Key fields |
|---|---|---|
| `NotificationPreferences` | `notification_preferences` | `UserId` (PK), `EmailAddress`, `PhoneNumber?`, `SmsEnabled`, `PushEnabled` (email is always on and not a stored flag — CLAUDE.md "email is mandatory") |
| `NotificationDelivery` | `notification_deliveries` | `Id`, `SourceMessageId`, `RecipientUserId`, `Channel` (`Email`/`Sms`/`Push`/`InApp`), `Status` (`Sent`/`Failed`), `FailureReason?`, `DeliveredAt`, `Subject`, `Body` (added 2026-12-05, populated on every channel), `IsRead`, `ReadAt?` (added 2026-12-05, meaningful only for `InApp` rows) |
| `ProcessedNotificationMessage` | `processed_notification_messages` | `MessageId` (PK), `MessageType`, `ProcessedAt` |
| `SalesProjection` | `sales_projections` | `(EventId, TicketTypeId)` (PK), `TicketsSold`, `LastUpdatedAt` |
| `AttendanceProjection` | `attendance_projections` | `(EventId, TicketTypeId)` (PK), `TicketsIssued`, `TicketsScanned`, `LastUpdatedAt` |

`ReminderClaims` (named in the spec for the 24-hour reminder scheduler) is **not implemented** in this slice — see Known gaps.

## API endpoint reference

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `GET /api/notifications/preferences` | Any authenticated user | — | `200 { userId, emailAddress, phoneNumber?, emailEnabled, smsEnabled, pushEnabled }` | — |
| `PUT /api/notifications/preferences` | Any authenticated user | `{ smsEnabled, pushEnabled, phoneNumber? }` | `200` updated preferences | `400` `smsEnabled: true` with no phone number on file or in the request (fixed 2026-12-05, docs/full-functional-test.md minor issue #2 — previously silently saved) |
| `GET /api/reports/sales?eventId=&format=csv\|pdf` | `Organizer` (own events only) or `Administrator` role | — | `200` file download (`text/csv` or `application/pdf`) | `400` unsupported format; `403` Organizer does not own the event; `404` event not found |
| `GET /api/reports/attendance?eventId=&format=csv\|pdf` | `Organizer` (own events only) or `Administrator` role | — | `200` file download | `400` unsupported format; `403` Organizer does not own the event; `404` event not found |
| `GET /health` | none | — | liveness only | — |
| `GET /ready` | none | — | readiness: `postgres` (`NotificationDbContext.Database.CanConnectAsync`), `rabbitmq` (short-lived connection open/close). `200` only if both succeed; `503` otherwise. | — |

Report endpoints check the `Organizer`/`Administrator` role via the forwarded identity but do not verify that the calling organizer owns the specific event (would need an extra Catalog REST round trip) — a documented gap, not a silent omission.

**In-app notification inbox (added 2026-12-05, derived requirement — see above):**

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `GET /api/notifications/mine?page=&pageSize=` | Any authenticated user | — | `200 PagedResult<{ notificationId, subject, body, isRead, deliveredAt }>` (own `InApp` rows only, newest first; `pageSize` default 20, max 100) | — |
| `GET /api/notifications/mine/unread-count` | Any authenticated user | — | `200 { unreadCount }` | — |
| `POST /api/notifications/mine/mark-all-read` | Any authenticated user | — | `204` | — (idempotent — a repeat call with nothing unread is a no-op) |
| `POST /api/notifications/{id}/read` | Any authenticated user | — | `204` | `403` the notification belongs to a different user; `404` not found |

## Important services and collaborators

- **Factory Method** — `NotificationCreator` (abstract) / `EmailNotificationCreator`, `SmsNotificationCreator`, `PushNotificationCreator`, `InAppNotificationCreator` (4th participant, added 2026-12-05): each shapes a channel-neutral `NotificationContent` into its own `NotificationProduct` (`EmailNotificationProduct`/`SmsNotificationProduct`/`PushNotificationProduct`/`InAppNotificationProduct`). Callers (`NotificationSendingSubscriber`) depend only on the abstract `NotificationCreator`.
- **Observer** — `NotificationEventPublisher` fans each consumed message out to `NotificationSendingSubscriber` (sends simulated notifications via the Factory Method products), `ReportingSubscriber` (updates the sales/attendance projections), `AuditSubscriber` (structured log per message), and `BookingCascadeSubscriber` (added 2026-12-05 — cascades `EventCancelled` into Booking, see above) — each subscriber's exception is caught and logged independently so one failure never blocks the others.
- **Template Method** — `ReportExporter.Export()` fixes the `LoadData`/`Transform` steps (identity hooks here — rows arrive already queried); `CsvReportExporter` and `PdfReportExporter` each override only `Format`/`Write`. The PDF exporter hand-builds a minimal valid single-page PDF (no new NuGet dependency, per CLAUDE.md "do not introduce ... frameworks ... without approval"); reports over ~45 rows are truncated with a notice line rather than paginated — documented limitation.
- **`SimulatedNotificationSender`** — logs what would have been sent and always succeeds (CLAUDE.md "providers remain simulated").
- **`RabbitMqNotificationConsumer`** — the platform's sole consumer; see "Consumption and dedup" above.

## Configuration

| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:NotificationDb` | Npgsql connection string | injected by Compose |
| `RabbitMq:HostName`/`UserName`/`Password`/`QueueName` | Consumer connection | injected by Compose; queue `platform.notifications.v1` |
| `ServiceCredentials:Inbound` | Shared secret this service would require from callers (unused — this service exposes no internal endpoints of its own) | injected by Compose |
| `ServiceCredentials:CatalogBaseUrl`/`BookingBaseUrl` | Internal REST destinations used | `http://catalog-identity-api:8080` / `http://booking-api:8080` (Compose) |
| `ServiceCredentials:PaymentBaseUrl` | Reserved for future Payment REST calls (receipts) | present in scaffold, unused this slice |

## Requirement coverage

Implements, in this slice: the sole-consumer RabbitMQ architecture with processed-message deduplication (duplicate replay produces exactly one effect); per-subscriber failure isolation; full notification delivery for `UserRegistered` and for the four Booking-originated message types via the new cross-service booking-lookup hop; channel preferences with mandatory email and optional Sms/Push; CSV/PDF report export via the Template Method; the Factory Method/Observer/Template Method design patterns as real runtime behavior (17-design-patterns.md).

## Known gaps / deferred verification

- **In-app notification inbox added 2026-12-05** (derived requirement — see above). Live-verified against the running Compose stack: a fresh registration produces an unread `InApp` row visible via `GET /notifications/mine`; `POST /notifications/mine/mark-all-read` clears the unread count while the item remains listed with `isRead: true`; `POST /notifications/{id}/read` returns `403` for a notification belonging to a different user and `404` for a nonexistent id.
- **24-hour reminder scheduler and `ReminderClaims`** are not implemented. The spec's "required" notification list (booking confirmation, payment success, ticket issue, cancellation, refund, 24h reminder) only partially maps onto the actual fixed RabbitMQ message set (`UserRegistered`/`EventCancelled`/`TicketIssued`/`BookingCancelled`/`PaymentFailed`/`RefundCompleted`); a reminder needs a time-based scheduler independent of message consumption, deferred.
- **`EventCancelled` per-attendee email fan-out** is still not implemented (the business-state cascade into Booking is, as of 2026-12-05 — see above); `EventCancelledPayload` still carries no list of affected ticket holders for `NotificationSendingSubscriber` to email.
- ~~Revenue amounts and ticket-scan counts are not tracked~~ — fixed 2026-12-05, see "Sales/attendance projection gaps" above.
- ~~No RabbitMQ dead-letter exchange~~ — fixed 2026-12-03: a message that fails processing is nacked without requeue and now lands in `platform.notifications.v1.dlq` via the queue's `x-dead-letter-exchange` argument (`RabbitMqTopology.DeclareAsync`), rather than being dropped. Replay is manual, not automated.
- ~~Report ownership check is role-only, not per-event organizer ownership~~ — fixed 2026-12-03: `GetSalesReportHandler`/`GetAttendanceReportHandler` now compare the forwarded caller id (`GetSalesReportQuery.CallerId`/`GetAttendanceReportQuery.CallerId`, sourced from `ReportsController`'s `ClaimTypes.NameIdentifier`) against `CatalogEventDto.OwnerId` and return `403` on mismatch; Administrator bypasses the check.
- ~~Reports for a Cancelled event 404~~ — fixed 2026-12-03: Catalog's `InternalController.GetEventAsync` now passes `CallerRole: UserRole.Administrator` to `GetEventDetailHandler`, since the protected internal endpoint is only ever reached by a trusted internal service, not an end user — the anonymous/Published-only visibility rule no longer applies to this call. Reports for Draft/Cancelled events now resolve correctly (subject to the ownership check above).
- **PDF export** is a hand-built minimal single-page PDF, not a general-purpose paginated report — see Template Method section above.
- Automated test coverage (ten-duplicate-delivery test, restart-drain timing, report-filter/content tests) is out of scope per project-phase decision; no test project exists.
- **Migrations/policy review (Phase 10 H6, 2026-12-03):** confirmed by code read that `Program.cs` calls `dbContext.Database.Migrate()` at startup before `app.Run()`, the same pattern used by Catalog, Booking, and Payment — zero manual schema steps required anywhere.
