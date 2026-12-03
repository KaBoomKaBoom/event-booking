# Catalog & Identity Service

> **Status:** Roadmap phase 4 vertical slice implemented: registration/login/refresh/logout, organizer event CRUD + publish/cancel/clone, festivals, organizer approval, EF Core persistence with migrations, Redis cache-aside, RabbitMQ notification outbox publisher. Not yet implemented: profile/preferences endpoints (FR-04), a browsable pending-organizer-requests admin view, numbered-seat inventory (owned by Booking, not Catalog), and any internal REST call to Booking (Booking has no endpoint yet to receive one). **Docker Compose health verification remains deferred at user request** — everything below is verified by `dotnet build` (0 warnings) and `dotnet ef migrations add` (validates the full EF model) only, not by running the stack.

## Authoritative specification

See [Catalog & Identity implementation specification](../implementation/07-catalog-identity-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md), and [design patterns](../implementation/17-design-patterns.md).

## Architecture and ownership

`src/Services/CatalogIdentity/`, hexagonal layering, dependency direction `Api -> Application -> Domain`, `Infrastructure -> Application/Domain` (verified: `dotnet build EventBooking.slnx` succeeds with 0 warnings; no cross-service project reference exists).

- **Domain** (`Domain.csproj`, no framework/infra references): `Users/` (`User`, `Session`, `RefreshToken`, `UserRole`, `UserStatus`), `Events/` (`Event`, `TicketType`, `EventStatus`, `AdmissionMode`, `EventBuilder`/`IEventBuilder`/`EventDirector`, `IPrototype<T>`, `EventComponent`, `SingleEvent`), `Festivals/` (`Festival`), `Common/` (`Money`, domain exceptions).
- **Application**: `Abstractions/` (ports: `IUserRepository`, `ISessionRepository`, `IRefreshTokenRepository`, `IEventRepository`, `IFestivalRepository`, `IPasswordHasher`, `IOpaqueTokenGenerator`, `IClock`, `IUnitOfWork`, `INotificationOutboxWriter`), `Users/Commands/`, `Events/Commands/`, `Events/Queries/`, `Festivals/Commands/`, `Common/` (application exceptions, `AuthPolicy`).
- **Infrastructure**: `Persistence/` (`CatalogDbContext`, design-time factory, migrations, `CatalogDataSeeder`), `Repositories/` (`EfUserRepository`, `EfSessionRepository`, `EfRefreshTokenRepository`, `EfEventRepository`, `AuthorizingEventRepositoryProxy`, `EfFestivalRepository`), `Caching/` (`CachingEventRepositoryProxy`, cache DTOs), `Security/` (`Pbkdf2PasswordHasher`, `OpaqueTokenGenerator`, `SystemClock`), `Notifications/` (`EfNotificationOutboxWriter`, `RabbitMqNotificationOutboxPublisher`, `RabbitMqOptions`), `Auth/` (`SessionCookieAuthenticationHandler`, `CsrfProtectionMiddleware`).
- **Api**: `Controllers/` (`AuthController`, `EventsController`, `FestivalsController`, `AdminController`), `Contracts/` (HTTP request/response DTOs, distinct from Application DTOs and EF entities; `AuthCookieWriter`), `ExceptionHandling/` (`CatalogExceptionMiddleware`). Composition root is `Program.cs`.

Private persistence database: Postgres schema `catalog_identity` only, owned exclusively by this service (`ConnectionStrings:CatalogDb`); no other service reads it.

## Entity definitions

| Entity | Table | Key fields |
|---|---|---|
| `User` | `users` | `Id`, `NormalizedEmail` (unique), `PasswordHash`, `DisplayName`, `Phone?`, `Role` (Attendee/Organizer/Administrator), `Status` (Active/Inactive), `OrganizerApproved`, `FailedLoginCount`, `LastFailedLoginAt?`, `LockoutUntil?`, `CreatedAt` |
| `Session` | `sessions` | `Id`, `UserId`, `TokenHash` (unique, SHA-256 of the opaque session cookie value), `ExpiresAt`, `RevokedAt?`, `CreatedAt` |
| `RefreshToken` | `refresh_tokens` | `Id`, `UserId`, `FamilyId`, `TokenHash` (unique), `ExpiresAt`, `RevokedAt?`, `RotatedAt?`, `ReplacedByTokenId?`, `CreatedAt` |
| `Event` | `events` | `Id`, `OwnerId`, `Status` (Draft/Published/Cancelled), `Title`, `Description`, `Venue`, `StartsAt`, `EndsAt`, `Category`, `City`, `AdmissionMode` (GeneralAdmission/NumberedSeats), `Version`, `CreatedAt`, `CancelledReason?`, `CancelledAt?`; owns `TicketTypes` |
| `TicketType` | `ticket_types` | `Id`, `EventId`, `Name`, `Price` (`decimal(18,2)` + 3-letter currency, mapped as an EF Core complex type), `Quantity`, `SalesStart`, `SalesEnd` |
| `Festival` | `festivals` | `Id`, `OwnerId`, `Title`, `CreatedAt`; `Items` (child `EventComponent`s) is in-memory only, not EF-mapped |
| `FestivalItemRow` (Infrastructure-only, not a Domain type) | `festival_items` | `Id`, `FestivalId`, `EventId` (unique pair) — join row the repository uses to reassemble `Festival.Items` |
| `NotificationOutboxRow` (Infrastructure-only) | `notification_outbox` | `Id`, `MessageType`, `Version`, `OccurredAt`, `Producer`, `CorrelationId`, `IdempotencyKey`, `PayloadJson`, `PublishedAt?`, `Attempts`, `LastError?` |

Domain entities use private constructors/setters; EF Core's backing-field convention reads/writes them directly, so there is no public mutation surface that exists purely for persistence. `Festival`/`Event` additionally expose `FromPersisted`/`Rehydrate` static factories used only by repositories and the caching proxy to reconstruct an aggregate with its already-assigned identity (new work is always created through `EventBuilder`/`Festival.Create`, never through these).

Migration: `Infrastructure/Persistence/Migrations/20261202162348_InitialCreate.cs`, generated via `dotnet ef migrations add` against the design-time factory (validates the full EF model without a running Postgres) and applied automatically at API startup via `Database.Migrate()` — no manual database step is ever required.

## API endpoint reference

All public endpoints are routed through the gateway at `/api/auth`, `/api/events`, `/api/festivals`, `/api/admin` (see `src/Gateway/ApiGateway/appsettings.json`). `/api/internal/*` is never routed by the gateway and is reached only behind `UseServiceCredentialValidation()`.

### Internal (`InternalController`, phase 4 — not routed by the gateway)

| Method/path | Caller | Request | Success | Error cases |
|---|---|---|---|---|
| `POST /api/internal/sessions/validate` | Gateway | `{ rawSessionToken }` | `200 { valid, userId?, role?, status? }` (same hash/lookup logic as `SessionCookieAuthenticationHandler`) | `valid: false` on any invalid/expired/inactive session — never a 4xx, so the Gateway can distinguish "no session" from a transport failure |
| `GET /api/internal/users/{id}` | Booking (active-user check), Notification (recipient lookup) | — | `200 UserSummaryDto{ userId, email, role, status }` | `404` user not found |
| `GET /api/internal/events/{id}` | Booking's saga, Notification & Reporting's reports | — | `200 EventDetailDto` (reuses `GetEventDetailHandler` with `CallerRole: Administrator`, full visibility regardless of status — this is a trusted internal caller behind the service-credential check, not an end user) | `404` not found |

Every error response uses the shared `ProblemResponse` shape (`BuildingBlocks.Contracts.ApiConventions`) with the correlation ID attached, via `CatalogExceptionMiddleware`: 401 for `AuthenticationFailedException`/`AccountLockedOutException`, 403 for `ForbiddenException`/`OwnershipViolationException`, 404 for `NotFoundException`, 409 for `ConflictException`/`DomainValidationException`/`InvalidStateTransitionException`.

### Auth (`AuthController`, cookie-only — FR-01/FR-02)

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `POST /api/auth/register` | anonymous | `{ email, password, displayName }` | `200 { userId }` | `409` duplicate email or weak password |
| `POST /api/auth/login` | anonymous | `{ email, password }` | `200 { userId, role }` + sets `eb_session` (HttpOnly, 15 min), `eb_refresh` (HttpOnly, 7 day), `eb_csrf` (readable) cookies | `401` bad credentials (generic, no user enumeration) or account locked out |
| `POST /api/auth/refresh` | `eb_refresh` cookie | — | `200 { userId, role }` + rotated cookies | `401` missing/invalid/expired/reused refresh token (reuse revokes the whole token family) |
| `POST /api/auth/logout` | session cookie | — | `204`, cookies cleared | `401` no/invalid session |

### Events (`EventsController` — FR-06/FR-07/FR-09/FR-11/FR-12)

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `GET /api/events` | anonymous | query: `search`, `category`, `city`, `page`, `pageSize` — all three text params are case-insensitive partial (`ILIKE %...%`) matches, not exact (fixed 2026-12-03; see Known gaps) | `200 PagedResult<EventSummaryResponse>` — Published events only | — |
| `GET /api/events/{id}` | anonymous or owner/Administrator | — | `200 EventDetailResponse` (ticket types included; **no availability field** — see "Known gaps") | `404` if not Published and caller is not the owner/an Administrator |
| `GET /api/events/mine` | Organizer | query: `page`, `pageSize` | `200 PagedResult<MyEventSummaryResponse>` — **all** of the caller's own events (Draft/Published/Cancelled), owner-scoped server-side from the session claim, not a request parameter | `401`/`403` non-Organizer |
| `POST /api/events` | Organizer (approved) | `CreateEventRequest` (title/description/venue/schedule/category/city/admissionMode/ticketTypes[]) | `201 { eventId }` (Draft) | `403` not an approved organizer; `409` invalid schedule/ticket data |
| `PUT /api/events/{id}` | owning Organizer | `UpdateEventRequest` | `204` | `403` not owner; `404` not found; `409` not Draft |
| `POST /api/events/{id}/publish` | owning Organizer | — | `204` | `403`/`404`; `409` not Draft, no ticket types, or start not in the future |
| `POST /api/events/{id}/cancel` | owning Organizer | `{ reason }` | `204`, enqueues `EventCancelled` notification | `403`/`404`; `409` already Cancelled |
| `POST /api/events/{id}/clone` | owning Organizer | `{ newStartsAt, newEndsAt }` | `201 { eventId }` (new Draft, Prototype pattern) | `403`/`404`; `409` invalid new schedule |

### Festivals (`FestivalsController` — FR-10, Composite pattern)

Added 2026-12-03: public browse/detail plus an owner-scoped "mine" list, closing the "create-only,
no way to ever list or view a festival again" gap flagged in `docs/backend-frontend-coverage.md`.
A festival's `Status` is derived from its children exactly like `Festival.Status` in the domain
(Draft if empty or all-Draft, Published if any child is Published, Cancelled if all children are
Cancelled) — there is no separate stored status column. Public visibility mirrors `EventsController`'s
pattern exactly: a Draft/Cancelled festival (no Published child) 404s for an anonymous caller or a
non-owner/non-Administrator, but remains visible to its owner or an Administrator.

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `GET /api/festivals?page=&pageSize=` | public | query: `page`, `pageSize` (clamped 1-100) | `200 PagedResult<FestivalSummaryResponse>` — only festivals with ≥1 Published child | — |
| `GET /api/festivals/{id}` | public (owner/Administrator see Draft/Cancelled too) | — | `200 FestivalDetailResponse` (aggregate schedule/price range plus each child event's own summary) | `404` not found, or exists but not visible to this caller |
| `GET /api/festivals/mine` | Organizer | query: `page`, `pageSize` | `200 PagedResult<FestivalSummaryResponse>` — all of the caller's own festivals, any status | `403` not Organizer |
| `POST /api/festivals` | Organizer (approved) | `{ title }` | `200 { festivalId }` | `403` not an approved organizer |
| `POST /api/festivals/{id}/events` | owning Organizer | `{ eventId }` | `204` | `403` not festival/event owner; `404`; `409` event already in the festival |

Known gap carried over from the domain (not fixed by this change — same class of bug as the
Booking-side EUR-quote fix, but in Catalog): `Festival.GetPriceRange()`/`SingleEvent.GetPriceRange()`
label a mixed-currency aggregate with whichever child's currency happens to be first, rather than
rejecting or separating by currency. Same reasoning as the earlier decision not to add a
mixed-currency invariant anywhere in Catalog — `TicketType`/`EventBuilder`/`CreateEventHandler` still
don't enforce single-currency-per-event either, so this was already latent before festivals existed.

### Admin (`AdminController` — FR-05, partial)

| Method/path | Auth | Request | Success | Error cases |
|---|---|---|---|---|
| `GET /api/admin/users?search=` | Administrator | query: `search` (email substring, case-insensitive) | `200 List<UserSearchResultResponse>` (id/email/displayName/role/organizerApproved — never password hashes or token material), capped at 25 results, ordered by email | `400` if `search` is missing or under 2 characters (`validation_failed`) |
| `POST /api/admin/users/{userId}/approve-organizer` | Administrator | — | `204` | `404` user not found |

`GET /api/admin/users` is how an admin discovers who to approve — there is no self-service "request organizer status" flow (explicit scope decision; see the Phase 10 follow-up plan). Deactivation/reactivation and platform statistics remain **not implemented** (FR-05/FR-30 are Could-priority; only the minimum needed to unblock the Organizer approval flow end-to-end was built — see "Known gaps").

### Operational

| Method/path | Classification | Behavior |
|---|---|---|
| `GET /health` | operational | Liveness only (no readiness-tagged checks run). |
| `GET /ready` | operational | Readiness: `postgres` (`CatalogDbContext.Database.CanConnectAsync`), `redis` (`IConnectionMultiplexer` ping), `rabbitmq` (short-lived connection open/close against the configured broker). `200` only if all three succeed; `503` otherwise. |

## Important services

- `EventBuilder`/`EventDirector` (Domain, Builder pattern) — the only way to construct a valid `Event`; `Build` defers every invariant check (title/venue/schedule/category/city/ticket types) to one place.
- `Event.Clone`/`TicketType.Clone` (Domain, Prototype pattern) — independent deep copy with a new identity, used by `CloneEventHandler` for FR-09.
- `EventComponent`/`SingleEvent`/`Festival` (Domain, Composite pattern) — uniform schedule/price-range/cancel surface over a single event or a festival; cancelling a festival propagates to every child event.
- `AuthorizingEventRepositoryProxy` + `CachingEventRepositoryProxy` (Infrastructure, Proxy pattern) — composition order is `EfEventRepository` → `CachingEventRepositoryProxy` (Redis cache-aside around the two public read paths, 60s TTL, no active invalidation on mutation — a documented staleness bound) → `AuthorizingEventRepositoryProxy` (protection proxy: independently re-checks event ownership rather than trusting the wrapped adapter). Only the outermost proxy is registered as `IEventRepository`. `GetByOwnerAsync` (backs `GET /events/mine`) is never cached — it is always owner-scoped and low-traffic, and an organizer must see their own just-created/just-published/just-cancelled event immediately, not after a stale-cache window.
- `SessionCookieAuthenticationHandler` (Infrastructure) — custom `AuthenticationHandler` validating the opaque session cookie against `Sessions` on every request; no JWT anywhere.
- `CsrfProtectionMiddleware` (Infrastructure) — double-submit-cookie CSRF check (`eb_csrf` cookie + `X-Csrf-Token` header) **plus an `Origin`/`Referer` check** on unsafe methods once a session cookie is present, per the security specification's "anti-CSRF tokens and origin checks" (fixed 2026-12-03 — the origin check was previously missing). **Token contract**: `eb_csrf` is deliberately non-HttpOnly so a caller can read it client-side; the header value must be the raw (decoded) cookie value, not the percent-encoded form a `Set-Cookie`/cookie-jar shows — the middleware compares against `HttpContext.Request.Cookies["eb_csrf"]`, which ASP.NET Core already URL-decodes, so a caller reading `document.cookie` directly must `decodeURIComponent` it before echoing it back (the frontend's `apiClient` does this in `withCsrfHeader`/`getCookie`). **Origin contract**: the request's `Origin` header (falling back to `Referer` if `Origin` is absent) must match one of `Cors:AllowedOrigins` (`CsrfAllowedOriginsOptions`, the same config key the Gateway's CORS policy uses); an empty allowlist (e.g. local dev without `FRONTEND_ORIGIN` set) skips the check rather than rejecting everything.
- `Pbkdf2PasswordHasher` (Infrastructure) — PBKDF2-SHA256, 100,000 iterations (NFR-15 floor).
- `RabbitMqNotificationOutboxPublisher` (Infrastructure, `BackgroundService`) — polls `notification_outbox` every 2s, publishes with the versioned envelope and publisher confirms, marks rows published only on confirmation; rows failing past 10 attempts are left unpublished with `LastError` recorded (an outbox-level dead letter, separate from the broker-level DLX below). `RabbitMqTopology.DeclareAsync` (shared by every producer/consumer against this queue) declares `platform.notifications.v1` with `x-dead-letter-exchange` pointing at a durable `platform.notifications.v1.dlx` fanout exchange bound to a durable `platform.notifications.v1.dlq` queue — a message the consumer nacks without requeue lands there instead of being dropped. Replay is manual (RabbitMQ management UI/`rabbitmqadmin`, e.g. "move messages" from the DLQ back to the main queue); no automated replay exists.
- `CatalogDataSeeder` (Infrastructure) — startup-only; seeds one Administrator and one approved Organizer + one **published general-admission event** when `Seed:AdminEmail`/`Seed:AdminPassword` are configured and that admin does not already exist (roadmap phase-3 vertical-slice requirement; without it no account could ever reach Administrator, since there is no self-service path to that role).
- `ServiceObservabilityExtensions`/`ServiceCredentialExtensions` (`BuildingBlocks.Observability`) — unchanged from phase 2/3.
- `ValidateSessionHandler`/`GetUserSummaryHandler` (Application, phase 4) — back the new internal endpoints the Gateway and Booking depend on; `ValidateSessionHandler` duplicates (does not refactor) `SessionCookieAuthenticationHandler`'s hash/lookup logic to avoid risk to the working cookie-auth path.

## Configuration

`appsettings.json` keys (all overridden by Compose environment variables; no secrets committed): `ConnectionStrings:CatalogDb`, `Redis:ConnectionString`, `RabbitMq:HostName/Port/UserName/Password/QueueName`, `Cookies:SessionLifetimeMinutes` (15, also hardcoded as `AuthPolicy.SessionLifetime` in Application)/`RefreshLifetimeDays` (7, `AuthPolicy.RefreshLifetime`), `ServiceCredentials:Inbound`/`BookingBaseUrl`, `Cors:AllowedOrigins`, `Seed:AdminEmail`/`AdminPassword` (seeding is a no-op unless both are set).

## Operational behavior

- Migrations apply automatically at startup (`Database.Migrate()`), then `CatalogDataSeeder` runs conditionally.
- Every command commits its aggregate change and any staged outbox row in one `SaveChangesAsync` call (same `DbContext`/transaction), satisfying the outbox-reliability requirement for `UserRegistered` and `EventCancelled`.
- Login failures record a rolling 15-minute failure count on `User`; the 5th failure inside that window locks the account for 15 minutes (`User.RecordFailedLogin`).
- Refresh rotates on every call; presenting an already-rotated/revoked refresh token revokes its entire token family (reuse detection), per the proposed default in [16-open-questions-and-assumptions.md](../implementation/16-open-questions-and-assumptions.md).

## Requirement coverage

Implemented: FR-01, FR-02, FR-03 (role recheck in every handler, not just the cookie claim), FR-06, FR-07, FR-09, FR-10, FR-11, FR-12 (without availability), part of FR-05 (organizer approval only), NFR-15 (PBKDF2 ≥100k iterations), NFR-20 (layering), part of NFR-13 (outbox + publisher confirms; see gaps), part of the Redis cache-aside NFR.

Not implemented / deferred: FR-04 (profile/preferences endpoints), the remainder of FR-05 (deactivation, pending-requests view), FR-08 beyond recording `AdmissionMode` (seat/GA inventory itself is Booking's), the availability portion of FR-12 (needs a Booking internal REST endpoint that does not exist yet), active cache invalidation on event mutation (bounded 60s staleness instead).

## Known gaps

1. **No Booking internal REST client yet.** Event detail cannot show availability, and Catalog cancellation does not (and currently cannot) tell Booking to release inventory/cancel bookings — Booking has no internal endpoint to call. This is an open integration point for when Booking's own slice is built, not a Catalog defect.
2. Cache entries are not invalidated on publish/cancel/update; they simply expire after 60 seconds.
3. `RabbitMqNotificationOutboxPublisher`'s RabbitMQ.Client 7.3.0 usage (connection/channel/publisher-confirms API) compiles against the real package but has **not been exercised against a running broker** — Docker Compose verification was explicitly deferred by the user. Treat it as implemented-but-unverified.
4. ~~No readiness-tagged health checks are registered for Postgres/Redis/RabbitMQ~~ — fixed 2026-12-03: `/ready` now runs `PostgresHealthCheck`/`RedisHealthCheck`/`RabbitMqHealthCheck` (`Infrastructure/Health/`), all built on the already-referenced EF Core/StackExchange.Redis/RabbitMQ.Client APIs (no new package). RabbitMQ DLX/true dead-lettering remains a separate, still-open gap (see the roadmap's Hardening phase).
5. CSRF protection is a hand-rolled double-submit-cookie middleware, not ASP.NET Core's built-in antiforgery system; this was a scope/time trade-off for this slice and should be reviewed against the security specification before relying on it in a later phase.
6. ~~Logout silently failed the CSRF check~~ — fixed 2026-12-03 (see update log): the frontend never sent `X-Csrf-Token`, so every unsafe request including logout was 403'd before reaching the controller, leaving the session live. See [frontend.md](frontend.md) for the client-side half of the fix.
7. `GET /api/events/mine` does not gate on `OrganizerApproved` (unlike `POST /api/events`) — an unapproved Organizer gets back an empty list rather than a `403`. This is deliberate: viewing your own (necessarily empty, since `CreateEventHandler` already blocks creation) event list is harmless, and a `403` here would just be a confusing dead end in the organizer dashboard before approval.
8. `GET /api/admin/users` has no response caching and no index beyond the existing primary key/unique-email constraint — `ILIKE '%...%'` is a sequential scan. Acceptable at this project's scale (admin tool, capped at 25 results, not a public endpoint); would need a trigram index before any real user-volume use.
9. ~~`AdmissionMode.NumberedSeats` was selectable at event creation with no corresponding inventory/seat-map implementation in Booking (it silently behaved exactly like general admission)~~ — fixed 2026-12-03 (backend-frontend coverage gap fix): `CreateEventHandler` now rejects `NumberedSeats` with `400 validation_failed` ("create this event as General admission"), since implementing real seat-map inventory remains explicitly deferred by the roadmap. The frontend's organizer event form no longer offers the dropdown at all (`EventFormPage.tsx` always sends `GeneralAdmission`). Revisit both once numbered-seat inventory is actually built in Booking.
10. ~~`category`/`city` on `GET /api/events` required an exact, case-sensitive match while `search`
    fuzzy-matched `Title` only~~ — fixed 2026-12-03 (browser-verification follow-up): the frontend's
    search placeholder claimed "Title, category, or city" worked as one combined search, but the UI
    never even sent `category`/`city`, and the backend would have required an exact string anyway.
    `EfEventRepository.SearchPublishedAsync` now `ILIKE`-matches `category`/`city` the same way as
    `Title`; the frontend now has separate `category`/`city` inputs (`EventsListPage.tsx`) sending
    partial text. `Category` remains free-text with no canonical list anywhere in the domain — there
    is still no dropdown, by design, since no enum/allow-list exists to populate one from.

## Runtime status and update log

- 2026-12-03 — Implemented FR-10 festival read endpoints (`GET /api/festivals`, `GET /api/festivals/{id}`,
  `GET /api/festivals/mine`), closing the "create-only, no way to ever see a festival again" gap.
  `IFestivalRepository.ListPublishedAsync`/`ListByOwnerAsync` batch-reconstruct full `Festival`
  aggregates per page (no N+1) over the existing `festivals`/`festival_items`/`events` tables — no
  migration needed. `FestivalsController`'s class-level Organizer-only `[Authorize]` was replaced with
  per-action attributes (`EventsController`'s exact pattern) so the two new GET actions could be
  `[AllowAnonymous]`. Live-verified against the running stack: created a festival, added two Published
  events, confirmed it appears in `/festivals/mine` and the public `/festivals`/`/festivals/{id}`;
  created a second, Draft-only festival (one Draft child) and confirmed it is excluded from the public
  list and 404s on anonymous detail, while remaining visible to its owner via both `/mine` and detail;
  confirmed re-adding the same event still correctly 409s and a non-Organizer caller still gets `403`
  (unchanged domain/ownership checks, just re-verified after the controller attribute refactor).
- 2026-12-03 — Browser-verification follow-up: `EfEventRepository.SearchPublishedAsync` now
  `ILIKE`-matches `category`/`city` instead of requiring an exact string (see Known gaps #10).
  Live-verified: `GET /api/events?city=chis` now returns the Chisinau event (previously zero
  results); `GET /api/events?category=mus` returns events categorized "Music".
- 2026-12-03 — Backend-frontend coverage gap fix: `CreateEventHandler` rejects `AdmissionMode.NumberedSeats` server-side (see Known gaps #9); frontend admission-mode dropdown removed. Live-verified against the Compose stack: `POST /api/events` with `admissionMode: "NumberedSeats"` returns `400`; `GeneralAdmission` is unaffected.
- 2026-12-03 — Phase 10 (H6) lockout gate measured live against the running Compose stack: 5 consecutive wrong-password `POST /auth/login` attempts for one account each returned `401`, and a 6th attempt with the *correct* password still returned `401` with "Account is locked until `<timestamp>`..." — confirming `User.RecordFailedLogin`'s 5-failures/15-minute lockout (NFR-16) actually rejects the correct password while locked, not just further wrong ones.
- 2026-12-02 — Skeleton created (roadmap phase 2).
- 2026-12-02 — Phase 3: service-credential validation middleware wired ahead of any internal endpoint existing.
- 2026-12-02 — Phase 4: Domain/Application/Infrastructure/Api built out per this document. `dotnet build EventBooking.slnx` succeeds with 0 warnings; `dotnet ef migrations add InitialCreate` succeeds against the design-time factory (validates the EF model, including the Builder/Prototype/Composite domain types, without a running Postgres). Not run against a live stack (Docker check deferred).
- Deferred verification: automated testing remains out of scope for this project phase per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md); the quantitative NFR gates (cache hit ratio, p95 latencies, oversell test, notification delivery timing) are all unverified pending the deferred Docker Compose run.
- 2026-12-03 — Fixed the logout/CSRF bug reported during Phase 9 follow-up testing: `AuthCookieWriter.ClearAll` now passes explicit `CookieOptions` (matching each cookie's original `Append` options) to `Response.Cookies.Delete`, since a mismatched `Path`/`Secure`/`SameSite` can make a browser silently ignore a deletion; `CsrfProtectionExtensions.IssueCsrfCookie` now also sets `Path = "/"` on `eb_csrf` (previously omitted, unlike the other two cookies). Verified manually via curl against the live Compose stack: register/login → logout with the correct `X-Csrf-Token` returns `204` and the cookie jar is empty afterward; a repeat login as a *different* account in the same session (no manual cookie clearing) now succeeds, which was the reported failure. Confirmed the middleware still `403`s a request with a missing/incorrect header, i.e. protection itself wasn't weakened.
- 2026-12-03 — Added `GET /api/events/mine` (the organizer's own event dashboard list, all statuses) to close a Phase 9 follow-up gap: Organizer had no way to see their own events beyond the public Published-only catalog. New `IEventRepository.GetByOwnerAsync`, `MyEventsHandler`/`MyEventsQuery`, and the controller action; implemented through all three repository layers (`EfEventRepository`, pass-through in both proxies — no caching, see "Important services"). No migration needed — reuses the existing `Event.OwnerId`/`Status`/`CreatedAt` columns. `dotnet build` succeeds with 0 warnings. Verified against the live Compose stack: an organizer's `/mine` shows all their own events (Draft + Published) in the right statuses; a second organizer never sees the first's events; a non-Organizer gets `403`; public browse still excludes Drafts.
- 2026-12-03 — Added `GET /api/admin/users?search=` (email-substring lookup) so an admin can find who to approve as an Organizer — closes the other half of the Phase 10 follow-up plan's admin gap. New `IUserRepository.SearchByEmailAsync` (case-insensitive `ILIKE`, capped at 25, no decorator chain — `IUserRepository` has none), `SearchUsersHandler`/`SearchUsersQuery` (Application), `AdminController.SearchUsers`. Added a new `ValidationFailedException` → `400` mapping to `CatalogExceptionMiddleware` (mirroring Booking's existing `ValidationFailedException` convention, previously absent from this service since nothing here needed a 400 before). No migration — reuses existing `User` columns; never returns `PasswordHash` or token material. `dotnet build` succeeds with 0 warnings. Verified against the live Compose stack: search matches by substring; a too-short search returns `400`; a non-admin gets `403`; approving a found user then re-searching shows the flip from `organizerApproved:false`/`role:Attendee` to `true`/`Organizer`.
