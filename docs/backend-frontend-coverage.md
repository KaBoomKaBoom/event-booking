# Backend vs. Frontend Functionality Coverage

Inspected directly from code (not from `docs/`): every controller action in the four backend
services (`src/Services/*/Api/Controllers/*.cs`), the Gateway's route table
(`src/Gateway/ApiGateway/appsettings.json`), and every page/component in
`src/Frontend/src/features/**` plus the shared API client (`src/Frontend/src/api/client.ts`). Not a
line-count audit — a functional one: for each backend capability, is there a UI path that reaches it?

Legend: ✅ used by the frontend · ⚠️ partially used (some capability of the endpoint is unreachable) ·
❌ not used by the frontend at all · 🚫 not publicly routed by the Gateway (internal-only, correctly
unreachable from the browser by design).

## Catalog & Identity Service

| Backend endpoint | Frontend usage |
|---|---|
| `POST /api/auth/register` | ✅ `RegisterPage.tsx` |
| `POST /api/auth/login` | ✅ `LoginPage.tsx` |
| `POST /api/auth/refresh` | ✅ `session.tsx` (silent session recovery on app load), `client.ts` (401-retry-once) |
| `POST /api/auth/logout` | ✅ `NavSession.tsx` |
| `GET /api/events` (search/category/city/page/pageSize) | ✅ Fixed 2026-12-03 — `EventsListPage.tsx` now sends `search`/`category`/`city`/`page`, and the backend fuzzy-matches all three text params (`category`/`city` were previously exact-match, never wired by the UI anyway); a Previous/Next pager uses `page`/`pageSize`/`totalCount`. |
| `GET /api/events/{id}` | ✅ `EventDetailPage.tsx`, `EventFormPage.tsx` (edit prefill) |
| `GET /api/events/mine` | ✅ `OrganizerEventsPage.tsx`, `ReportsPage.tsx` |
| `POST /api/events` | ✅ `EventFormPage.tsx` (create) |
| `PUT /api/events/{id}` | ✅ `EventFormPage.tsx` (edit) — only title/description/venue/startsAt/endsAt/category/city, matching the backend's `UpdateEventRequest` shape (no ticket-type editing, by backend design) |
| `POST /api/events/{id}/publish` | ✅ `OrganizerEventsPage.tsx` |
| `POST /api/events/{id}/cancel` | ✅ `OrganizerEventsPage.tsx` |
| `POST /api/events/{id}/clone` | ✅ `OrganizerEventsPage.tsx` |
| `GET /api/festivals` | ✅ Fixed 2026-12-03 — new endpoint + `FestivalsListPage.tsx` (public, Published-only, paged). |
| `GET /api/festivals/{id}` | ✅ Fixed 2026-12-03 — new endpoint + `FestivalDetailPage.tsx`. |
| `GET /api/festivals/mine` | ✅ Fixed 2026-12-03 — new endpoint + `OrganizerFestivalsPage.tsx`. |
| `POST /api/festivals` | ✅ Fixed 2026-12-03 — `OrganizerFestivalsPage.tsx`. |
| `POST /api/festivals/{id}/events` | ✅ Fixed 2026-12-03 — same page. |
| `GET /api/admin/users?search=` | ✅ `AdminPage.tsx` |
| `POST /api/admin/users/{id}/approve-organizer` | ✅ `AdminPage.tsx` |
| `POST /api/internal/sessions/validate` | 🚫 Gateway-to-Catalog only, not routed publicly (correct) |
| `GET /api/internal/users/{id}` | 🚫 internal only (correct) |
| `GET /api/internal/events/{id}` | 🚫 internal only (correct) |

**Festivals (FR-10) — fixed 2026-12-03.** Previously create-only with zero UI and no way to ever list
or view a festival again. Added `GET /api/festivals`/`GET /api/festivals/{id}`/`GET /api/festivals/mine`
on the backend (no migration needed — new queries over existing tables) plus three frontend pages
(`FestivalsListPage`, `FestivalDetailPage`, `OrganizerFestivalsPage`). Scope limitation stated
explicitly rather than silently narrowed: booking a festival "as one unit" is still an open question
(`16-open-questions-and-assumptions.md`) — the detail page links each child event to the existing,
unchanged single-event booking flow rather than implementing a unified festival checkout.

**Admission mode mismatch — fixed 2026-12-03.** `EventFormPage.tsx` used to let an organizer pick
"Numbered seats" as an admission mode when creating an event, and the backend accepted and stored
it, but Booking never implemented seat-level inventory for it — it silently behaved exactly like
general admission. `CreateEventHandler` now rejects `AdmissionMode.NumberedSeats` server-side
(`400 validation_failed`), since implementing real seat-map inventory remains deferred by the
roadmap; the frontend's event form no longer offers the dropdown at all and always creates
`GeneralAdmission` events. See `docs/components/catalog-identity-service.md`'s 2026-12-03 entry.

## Booking Service

| Backend endpoint | Frontend usage |
|---|---|
| `POST /api/bookings` (reserve) | ✅ `EventDetailPage.tsx` — now sends `promoCode` (fixed 2026-12-03; previously never did despite the input not existing). |
| `POST /api/bookings/{id}/pay` | ✅ `BookingDetailPage.tsx` |
| `GET /api/bookings/mine` | ✅ `BookingsPage.tsx`, `TicketsPage.tsx` |
| `GET /api/bookings/{id}` | ✅ `BookingDetailPage.tsx`, `TicketsPage.tsx` |
| `POST /api/bookings/{id}/cancel` | ✅ Fixed 2026-12-03 — `BookingDetailPage.tsx` now shows a "Cancel booking" action (with an optional reason input) for `Reserved`/`Issued` bookings. Live-verified both paths: `Reserved` → `Cancelled`; `Issued` → `Refunded` with tickets set to `Cancelled` (the saga's refund-via-original-method step). |
| `POST /api/tickets/{code}/scan` | ✅ Fixed 2026-12-03 — new `TicketScanPage.tsx` at `/organizer/scan` (Organizer/Administrator), manual code entry (no camera). Live-verified: first scan of a code succeeds (`status: "Used"`); re-scanning the same code correctly returns `409 conflict` ("only an Issued ticket can be scanned"). |
| `GET /api/internal/bookings/{id}` | 🚫 internal only (correct) |

**Two real gaps, not just missing polish:** booking cancellation and ticket check-in are both
fully implemented, saga-integrated backend features (compensating transactions, refund-on-cancel,
once-only scan enforcement) that the frontend never surfaces. An attendee who reserves tickets has
no self-service way to cancel; an organizer has no way to scan tickets at an event.

## Payment Service

| Backend endpoint | Frontend usage |
|---|---|
| `GET /api/payment-methods` | ✅ `BookingDetailPage.tsx` (populates the payment method dropdown) |
| `POST /api/internal/payments/quote` | 🚫 internal only — Booking calls this server-side as part of the pay saga; the frontend never sees a quote directly (it computes its own client-side *estimate* from ticket prices, explicitly labeled "final price confirmed at payment" in `EventDetailPage.tsx`) |
| `POST /api/internal/payments` (charge) | 🚫 internal only, reached indirectly via Booking's `/pay` (correct) |
| `POST /api/internal/payments/{id}/refund` | 🚫 internal only, reached indirectly via Booking's `/cancel` — **but since the frontend never calls `/cancel` (see above), this refund path is never exercised through the UI at all today** |
| `POST /api/promo-codes` (create) | ✅ Fixed 2026-12-03 — new `PromoCodesPage.tsx` at `/organizer/events/{eventId}/promo-codes`, linked from each row of `OrganizerEventsPage.tsx`. |
| `GET /api/promo-codes?eventId=` (list) | ✅ Same page. Live-verified end-to-end: created a percentage code (`consumedUses: 0`), reserved and paid for a ticket with it, re-listed and confirmed `consumedUses: 1`. |

## Notification & Reporting Service

| Backend endpoint | Frontend usage |
|---|---|
| `GET /api/reports/sales` | ✅ `ReportsPage.tsx` (same-origin `<a href>` download, not fetch — correct for a file-attachment response) |
| `GET /api/reports/attendance` | ✅ `ReportsPage.tsx` |
| `GET /api/notifications/preferences` | ✅ Fixed 2026-12-03 — new `PreferencesPage.tsx` at `/settings` (any authenticated role). |
| `PUT /api/notifications/preferences` | ✅ Fixed 2026-12-03 — same page; live-verified a save round-trips correctly on a fresh `GET`. |

RabbitMQ-delivered notifications themselves (`UserRegistered`, `EventCancelled`, `TicketIssued`,
`BookingCancelled`, `PaymentFailed`, `RefundCompleted`) are backend-to-backend only by architecture
(CLAUDE.md: "RabbitMQ is used only for notification messages... Notification & Reporting is the sole
consumer") — there is no requirement or expectation that the frontend surface these directly, so
they are out of scope for this comparison, not a gap.

## API Gateway

No business functionality of its own (by design — "stateless: routing, cookie authentication
validation, coarse route policies, rate limiting, correlation IDs"). One thing worth noting:

- The Gateway's route table (`appsettings.json`) declares `promo-codes-route` pointing at the
  Payment cluster. As of 2026-12-03 Payment's `PromoCodesController` handles `/api/promo-codes/*`
  and, as of the same date, the frontend calls it too (see the Payment Service table above).

## Summary of frontend-facing gaps (backend exists, UI doesn't use it)

1. ~~**Festivals**~~ — **fixed 2026-12-03**, see the Catalog & Identity endpoint table above.
2. ~~**Booking cancellation**~~ — **fixed 2026-12-03**, see the `Booking` endpoint table above.
3. ~~**Ticket check-in/scanning**~~ — **fixed 2026-12-03**, see the `Booking` endpoint table above.
4. ~~**Notification preferences**~~ — **fixed 2026-12-03**, see the `Notification & Reporting` endpoint table above.
5. ~~**Event search filters**~~ — **fixed 2026-12-03.** `category`/`city` are now wired into
   `EventsListPage.tsx` alongside `search`, and a pager was added (see
   `docs/components/frontend.md`/`catalog-identity-service.md`'s 2026-12-03 entries). Found and
   verified by a browser-based check (`docs/backend-frontend-coverage-verification.md`), which also
   caught that the search placeholder promised fuzzy category/city matching the backend didn't
   actually do — fixed on both sides.
6. ~~**Promo codes**~~ — **fixed 2026-12-03, both pieces.** (a) `PromoCodesPage.tsx` now lets an
   organizer create/list promo codes (`POST`/`GET /api/promo-codes`); (b) `EventDetailPage.tsx` now
   has a "Promo code (optional)" input sent as `promoCode` on reserve. Both ends verified together
   end-to-end: created a code, reserved and paid with it, confirmed `consumedUses` incremented.

## Summary of backend-side gaps (surfaced by this comparison, not frontend's fault)

Both gaps originally found here are now fixed; both fixes surfaced in this session, not from the
frontend audit alone.

1. ~~Promo codes have no public API at all~~ — **fixed 2026-12-03.** Payment's
   `PromoCodesController` now implements organizer-scoped `POST`/`GET /api/promo-codes`
   (ownership-checked against Catalog, Administrator bypass), matching the Gateway's pre-existing
   `promo-codes-route`. See `docs/components/payment-service.md`. Fixing this also surfaced and
   fixed a second, previously-invisible bug: Booking's `ConfirmPaymentAsync` discarded a
   reservation's validated `promoCode` before quoting, so a code never actually discounted the
   charged price even when the reservation accepted it — see
   `docs/components/booking-service.md`'s 2026-12-03 entry. The frontend still has no UI for either
   side of this feature (see "frontend-facing gaps" #6 above) — that part is a frontend gap now,
   not a backend one.
2. ~~Numbered-seat admission mode is selectable at event creation but has no corresponding
   inventory/seat-map implementation in Booking~~ — **fixed 2026-12-03.** `CreateEventHandler`
   rejects `NumberedSeats` server-side instead of silently accepting an admission mode Booking can't
   enforce; the frontend's event form no longer offers it. See
   `docs/components/catalog-identity-service.md`.
