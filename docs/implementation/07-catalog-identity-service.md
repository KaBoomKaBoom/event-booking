# Catalog & Identity Service

## Boundary and structure

Owns users, roles, credentials, organizer status, profiles/preferences, events, festivals, ticket type definitions, cookie sessions/refresh records, and the notification outbox. It establishes secure opaque session/refresh cookies and sends notification messages. It does not own authoritative inventory, bookings, payments or reports. Projects follow Domain/Application/Infrastructure/API/composition-root rules in [solution conventions](03-solution-structure-and-conventions.md).

## HTTP contract

| Method/route | Auth | Behavior |
|---|---|---|
| `POST /api/auth/register` | public | Validate normalized unique email/password; hash; create attendee; enqueue `UserRegistered` notification message. |
| `POST /api/auth/login` | public | Verify hash, lockout state and active status; set opaque session cookie for 15m and refresh cookie for 7d. |
| `POST /api/auth/refresh` | refresh cookie | Validate/rotate the hashed refresh record and reset both secure cookies; no JWT is issued. |
| `GET /api/events` | public | Published events with title search, category/city/date filters and pagination; cache-aside. |
| `GET /api/events/{id}` | public | Details, ticket definitions/prices and short-lived availability retrieved from Booking over internal REST. |
| `POST /api/events` | Organizer | Build draft; owner is caller. |
| `PUT /api/events/{id}` | owner Organizer | Edit only permitted draft fields; invalidate cache; Booking reads current data over internal REST. |
| `POST /api/events/{id}/publish` | owner/approved Organizer | Validate schedule/tickets/capacity; set Published; Booking reads the published event over internal REST. |
| `POST /api/events/{id}/cancel` | owner/admin | Set Cancelled; call Booking's internal cancellation endpoint and enqueue `EventCancelled` notification message. |
| `POST /api/events/{id}/clone` | owner Organizer | Deep clone as Draft with new identity and dates. |
| `POST /api/festivals` | Organizer | Create composite. `POST /api/festivals/{id}/events` adds owned child. |
| profile/preferences endpoints | authenticated self | Edit name/phone/preferences; validate and persist. |
| admin approval/deactivation | Administrator | Optional FR-05; deactivated users cannot authenticate/reserve. |

Unspecified request/response schemas are proposed: use UUIDs, UTC timestamps, ISO currency, paginated `{items,page,pageSize,totalCount}`, and Problem Details. Every mutating request accepts an idempotency key where repeated submission could create an effect.

## Data model

`Users` (id, normalizedEmail unique, passwordHash, displayName, phone, status, role, organizerApproved, failedLoginCount, lockoutUntil, createdAt); `RefreshTokens` (hashed token, userId, expires/revoked/rotated timestamps); `Events` (id, ownerId, status, title, description, venue, startsAt, endsAt, category, city, admissionMode, version); `TicketTypes` (id, eventId, name, price decimal(18,2), currency, quantity, salesStart/End); `Festivals`/`FestivalItems` self/composition links; `NotificationOutbox` (message ID, type/version, payload, attempts, publishedAt). Foreign keys remain local. Never store payment credentials. Seed development users/events only through explicit development configuration.

## Rules and cache

Builder `Build` requires title, future schedule with end after start, venue, at least one ticket type, positive prices/quantities, sales period, and capacity at least ticket quantities. Only published events are public. Organizer ownership is checked server-side. Cache list/detail keys with bounded TTL; cache availability obtained from Booking over REST for only a few seconds. Availability is never used as authoritative reservation authorization.

## REST communication and notification producer

Expose internal `GET /api/internal/events/{id}` for Booking and Notification, and call Booking internal availability/cancellation endpoints through a service credential and Polly. Enqueue only `UserRegistered` and `EventCancelled` notification messages through the local outbox. Do not publish catalog business events and do not consume RabbitMQ messages.

## Pattern specifications

- **Builder:** `IEventBuilder`, `EventBuilder`, optional `EventDirector` construct valid aggregates; test invalid schedules and missing ticket types, and verify callers cannot create invalid events through a constructor shortcut.
- **Prototype:** `IPrototype<Event>`, `Event.Clone`, `TicketType.Clone`, `EventTemplateRegistry` deep-copy, reset ID/status/sales; test no shared mutable collections.
- **Proxy:** `EfEventRepository` is wrapped by `CachingEventRepositoryProxy` and `AuthorizingEventRepositoryProxy`; test cache hit/miss/invalidation and unauthorized mutation.
- **Composite:** `EventComponent`, `SingleEvent`, `Festival` implement capacity/price/schedule/cancel uniformly; test nested festival aggregation and ownership/cycle rejection.

## Verification

Automated unit, integration, pattern, and performance tests are out of scope. Implementation review must still cover migrations, unique email, lockout, cookie attributes/lifetimes, event ownership, internal REST credentials, cache invalidation, availability REST fallback and notification outbox behavior.
