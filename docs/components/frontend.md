# React Frontend

> **Status:** Must-have vertical slice implemented (roadmap phase 9), plus the full Phase 10 follow-up: a visual design system/app shell, real QR rendering, and both the Organizer dashboard (event CRUD + reports downloads) and the Administrator dashboard (user search + organizer approval). Update this document in the same change set as every frontend implementation change.

## Authoritative specification

See [frontend implementation specification](../implementation/05-frontend-specification.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [security specification](../implementation/11-security-specification.md).

## Architecture and ownership

Vite (`react-ts` template) at `src/Frontend/`, React 19 + TypeScript, React Router 7 (`react-router-dom`). Folder structure matches the proposed layout in [05-frontend-specification.md](../implementation/05-frontend-specification.md):

- `src/app/` — `App.tsx` (root bootstrap + `BrowserRouter` + route table; `AppNav` renders the app shell), `RouteGuard.tsx` (client-side role gating; presentation only, never an authorization boundary — shows a loading state while the session bootstrap is in flight), `NavSession.tsx` (login/register links when signed out; a role chip + logout button when signed in — redesigned 2026-12-05, see below), `WorkspaceMenu.tsx` (new 2026-12-05 — collapses Organizer/Administrator-only nav links into one popover), `useUnreadNotifications.ts` (new 2026-12-05 — extracted from `NavSession` so the Notifications link can live in the main nav list instead of the session area).
- `src/features/auth/` — `LoginPage.tsx`, `RegisterPage.tsx`.
- `src/features/events/` — `EventsListPage.tsx` (title/category/city search, Previous/Next pager, loading/empty/error states), `EventDetailPage.tsx` (per-ticket-type quantity inputs, max 6 per CLAUDE.md, reserve action).
- `src/features/festivals/` (new 2026-12-03, FR-10) — `FestivalsListPage.tsx` at `/festivals` (public, Published-only, paged, mirrors `EventsListPage`'s pager), `FestivalDetailPage.tsx` at `/festivals/:festivalId` (public; aggregate schedule/price range plus each child event linking to the existing, unchanged `/events/:eventId` booking flow — see the scope-limitation note in the Runtime status log).
- `src/features/bookings/` — `BookingsPage.tsx` (the signed-in user's bookings), `BookingDetailPage.tsx` (steps 3-5: countdown while `Reserved`, pay, confirmation/tickets, cancel action for `Reserved`/`Issued` — added 2026-12-03; redesigned 2026-12-05, see below), `BookingSteps.tsx` (new 2026-12-05 — presentational Reserve/Pay/Issued progress indicator).
- `src/features/tickets/` — `TicketsPage.tsx` (all Issued/Used tickets across the user's bookings; redesigned 2026-12-05 to show the event title and ticket-type name per group/card instead of a truncated booking id), `TicketCard.tsx` (shared QR-fallback rendering; accepts an optional `ticketTypeName`, added 2026-12-05).
- `src/features/organizer/` (new) — `OrganizerEventsPage.tsx` (the `/organizer/events` dashboard: lists `GET /events/mine` with status badges and per-row actions — Edit/Publish on a Draft, Cancel with a reason on a Published event always; Promo codes/Clone moved into a per-row `RowMenu` popover 2026-12-05, see below), `EventFormPage.tsx` (one form for both create and edit; ticket types can only be set at creation — `UpdateEventRequest` has no `ticketTypes` field, so editing shows the existing ticket types read-only; City/Category and Starts-at/Ends-at, and each ticket type's Price/Quantity and Sales-start/Sales-end, paired into a 2-column `.field-grid` 2026-12-05), `TicketScanPage.tsx` (manual-entry door check-in at `/organizer/scan`, Organizer/Administrator — added 2026-12-03), `PromoCodesPage.tsx` (create/list promo codes per event at `/organizer/events/:eventId/promo-codes`, reached from each `OrganizerEventsPage` row's `RowMenu` — added 2026-12-03), `OrganizerFestivalsPage.tsx` (new 2026-12-03, FR-10) at `/organizer/festivals` — create a festival, then add one of the organizer's own events to it per row via `GET /events/mine` as the picker source; a 409 on re-adding an already-attached event surfaces through the normal `ErrorState` path rather than being prevented client-side.
- `src/features/reports/ReportsPage.tsx` — event picker sourced from `/events/mine` for Organizer or the public `/events` list for Administrator (fixed 2026-12-03 — see Runtime status log), CSV/PDF format picker, two `<a>` downloads pointing straight at `GET /api/reports/{sales,attendance}` (that endpoint already sets `Content-Disposition: attachment`, so a same-origin navigation downloads with the session cookie attached — no blob/fetch plumbing needed).
- `src/features/admin/AdminPage.tsx` — email-substring search (client-side guards the same 2-character minimum the backend enforces, purely to avoid a round trip for an obviously-too-short query — the backend's own `400` is still the real check) plus an inline "Approve as organizer" action per unapproved result, with an optimistic local-state update on success rather than a full re-search.
- `src/features/settings/PreferencesPage.tsx` (new 2026-12-03) — `/settings`, any authenticated role. Email is shown read-only (`UpdatePreferencesRequest` has no email fields — mandatory per CLAUDE.md); SMS/push toggles plus a phone-number input, saved via a single `PUT`.
- `src/api/` — `types.ts` (flat decimal+currency fields matching the real backend JSON; no nested `Money` type), `client.ts` (typed fetch wrapper, unchanged transport contract).
- `src/components/` — `RequestState.tsx`, `ReservationCountdown.tsx` — now wired to real pages; `StatusBadge.tsx` (new) maps a booking/ticket/event status string to one of four badge tones (`success`/`pending`/`danger`/`neutral`) so color carries the same meaning everywhere a status appears; `RowMenu.tsx` (new 2026-12-05 — generic per-row overflow popover, reused by `OrganizerEventsPage`).
- `src/utils/formatDate.ts` (new 2026-12-05) — the only date-formatting call sites in the app; `formatDateTime`/`formatDate` wrap a module-level `Intl.DateTimeFormat` each (`dateStyle:"medium"` with/without `timeStyle:"short"`), replacing 9 previously-inconsistent inline `toLocaleString`/`toLocaleDateString` call sites across 7 files.
- `src/state/` — `session.tsx` (`SessionProvider`/`useSession`; bootstraps on mount via `POST /api/auth/refresh` against the Gateway directly, since there is no `GET /api/auth/session` endpoint; `role` is `"loading" | ClientRole | null` so `RouteGuard` can distinguish "still checking" from "signed out").
- `src/validation/` — unchanged.
- `src/accessibility/` — unchanged.

The frontend calls only `import.meta.env.VITE_GATEWAY_BASE_URL` (default `/api`); it has no direct dependency on any service or database. No authentication token is ever read, stored, or referenced in TypeScript — cookies are opaque to this code by design.

## Visual design system

`src/index.css` is still the only stylesheet (no CSS framework/UI library added — plain CSS, per CLAUDE.md's "no new frameworks without approval"). Design direction: "box office, not dashboard" — the signature element is the ticket stub (perforated-divider card, `.ticket-card`), reserved for actual tickets only; events/bookings/admin-style lists read as a left-aligned schedule board (`.event-list`/`.booking-list`/`.data-list`, row dividers, no boxed cards) rather than identical SaaS cards. One accent color (`--accent`, warm amber-gold) is reserved for primary actions and "active"/pending status; a deep green (`--success`) means paid/issued/approved, red (`--danger`) means cancelled/failed and only that. Numerals — price, countdown, ticket/QR codes — always render in the existing monospace stack (`--mono`, `.num`/`code`), a deliberate nod to register receipts.

Token vocabulary (`:root` in `index.css`):
- Color: `--paper`/`--ink`/`--ink-soft` (background/text), `--stub`/`--stub-weak` (dividers, secondary surfaces — named for ticket stock), `--accent`/`--accent-bg`/`--accent-ink`, `--link` (new 2026-12-05 — body-text link color, separate from `--accent`; see redesign log below), `--success`/`--success-bg`, `--danger`/`--danger-bg`, `--code-bg`. Full dark-mode override via `prefers-color-scheme` (unchanged mechanism, new palette). Back-compat aliases (`--text`, `--text-h`, `--bg`, `--border`) still resolve for any markup not yet touched.
- Spacing: `--space-1` (4px) through `--space-7` (48px); `--radius-sm` (4px, buttons/inputs/badges) and `--radius-lg` (10px, ticket stub only — the one rounded-card shape in the app).
- Class vocabulary: `.btn`/`.btn-primary`/`.btn-secondary`/`.btn-danger`/`.btn-link` (buttons; `.btn-primary:disabled` has its own stub-toned style since 2026-12-05, no longer relying on raw `opacity` on the bright accent); `.badge`/`.badge-success`/`.badge-pending`/`.badge-danger`/`.badge-neutral` (via the `StatusBadge` component); `.page-header`/`.page-header-actions` (title + action row, used by every list/detail page); `.field`/`.hint` (form layout — scoped to `.field` itself since 2026-12-05, not a `form` ancestor; see redesign log); `.field-grid` (new 2026-12-05 — 2-column form layout, collapses to 1 column under 640px); `.filters` (new 2026-12-05 — responsive filter-input row, `EventsListPage`); `.state-empty`/`.state-loading` (new 2026-12-05 — distinct dashed/pulsing treatment, previously identical to the plain `.state` box); `.event-list`/`.booking-list`/`.data-list` + `.event-card`/`.data-row` (schedule-board rows); `.ticket-card`/`.ticket-stub-divider`/`.ticket-admit` (the stub card); `.booking-steps` (new 2026-12-05 — Reserve/Pay/Issued progress indicator); `.workspace-menu`/`.workspace-menu-trigger`/`.workspace-menu-list` (new 2026-12-05 — popover menu, shared by `WorkspaceMenu` and `RowMenu`); `.row-action-panel` (new 2026-12-05 — bordered panel for `OrganizerEventsPage`'s Clone/Cancel inline forms).
- Content width: `--container-max` (new 2026-12-05, follow-up fix) — `#root`/`.app-nav`/`section` all
  share this one token, raised from a hardcoded `920px` to `1320px` after user feedback that the page
  read as not filling the screen (large, unintentional-looking side gaps at common 1440px+ desktop
  widths). Still centers and caps line length on very wide monitors; not a full-bleed/edge-to-edge
  layout.
- App shell: `App.tsx`'s `AppNav` renders `<header class="app-header"><nav class="app-nav">` — brand, a `.nav-links` list (Events/Festivals/My bookings/My tickets/Settings/Notifications, all `NavLink`s with `aria-current`-driven `.active` styling, added 2026-12-05) plus one `WorkspaceMenu` popover for Organizer/Administrator-only links, then `NavSession`'s `.session-area`/`.role-chip`. Below 640px a `.nav-toggle` button collapses `.nav-links` into a closed-by-default panel instead of wrapping to extra rows (added 2026-12-05 — redesign report finding #2).
- 360px usability: still no fixed pixel widths below the container; `@media (max-width: 480px)` adjusts `h1` size, `@media (max-width: 640px)` handles the nav collapse and `.field-grid`/`.filters` single-column fallback. Not Lighthouse/viewport-tool verified (deferred, see below) — checked by CSS/markup inspection only.

## Entity definitions (TypeScript API models)

Defined in `src/api/types.ts`, matching the real Catalog/Booking/Payment response shapes (proposed schemas where the source doesn't define one — see [16-open-questions-and-assumptions.md](../implementation/16-open-questions-and-assumptions.md)):

| Type | Shape | Notes |
|---|---|---|
| `ProblemResponse` | `type,title,status,code,detail,traceId,correlationId` | Mirrors the RFC 7807-style shape in 03-solution-structure-and-conventions.md. |
| `PagedResult<TItem>` | `items,page,pageSize,totalCount` | Used by `GET /events`. |
| `ClientRole` | `"Attendee"\|"Organizer"\|"Administrator"` | Presentation-only; never an authorization boundary. |
| `LoginResponse`/`RegisterResponse` | `{userId,role}` / `{userId}` | Register never auto-logs-in. |
| `EventSummaryResponse`/`EventDetailResponse` | id/title/category/city/startsAt/endsAt (+description/venue/`ticketTypes: TicketTypeResponse[]`) | `TicketTypeResponse` has flat `price: number` + `currency: string`, not a nested `Money`. |
| `ReserveItem`/`ReserveResponse` | `{ticketTypeId,quantity}` / `{bookingId,status,expiresAt}` | `expiresAt` is the sole source of truth for `ReservationCountdown`. |
| `PayResponse` | `{bookingId,status,failureReasonCode}` | `failureReasonCode` is `null` on success. |
| `BookingSummary` | `{bookingId,eventId,eventTitle: string\|null,status,total: number\|null,currency: string\|null,expiresAt}` | A plain array from `GET /bookings/mine`, not paginated. `eventTitle` added 2026-12-05. |
| `TicketSummary` | `{ticketId,ticketTypeId,qrCode,status}` | Part of `BookingDetail.tickets`. |
| `BookingDetail` | `{bookingId,eventId,status,paymentStatus,total,currency,expiresAt,tickets}` | `total`/`currency`/`tickets` are `null`/empty until paid/issued. |
| `PaymentMethod` | `{family,displayName}` | From `GET /payment-methods`; values: Card, PayPal, BankTransfer. |
| `NotificationSummary` | `{notificationId,subject,body,isRead,deliveredAt}` | From `GET /notifications/mine` (added 2026-12-05, derived requirement). |
| `UnreadCountResponse` | `{unreadCount}` | From `GET /notifications/mine/unread-count`, polled by `NavSession` for the nav badge. |

No client-side persistent entity/store exists; `SessionProvider` holds only an in-memory `role`/`userId` for UI shaping, re-derived from the server on every page load via `/auth/refresh`.

## API endpoint reference

Real calls made by this slice, all through the Gateway (`VITE_GATEWAY_BASE_URL`, default `/api`):

- `POST /auth/register` — `{email,password,displayName}` → `RegisterResponse`. `RegisterPage`.
- `POST /auth/login` — `{email,password}` → `LoginResponse`; sets session/refresh/csrf cookies server-side. `LoginPage`.
- `POST /auth/refresh` — no body → `LoginResponse` or `401`; used for session bootstrap on every app load (no session-read endpoint exists). `SessionProvider`.
- `POST /auth/logout` — 204. `NavSession`.
- `GET /events?search=&category=&city=&page=` — `PagedResult<EventSummaryResponse>`, public. `EventsListPage` (fixed 2026-12-03: previously sent only `search`, and discarded `page`/`pageSize`/`totalCount` — see Runtime status log).
- `GET /events/{id}` — `EventDetailResponse`, public. `EventDetailPage`.
- `GET /festivals?page=&pageSize=` — `PagedResult<FestivalSummaryResponse>`, public, Published-only. `FestivalsListPage` (new 2026-12-03).
- `GET /festivals/{id}` — `FestivalDetailResponse`, public (owner/Administrator also see Draft/Cancelled). `FestivalDetailPage` (new 2026-12-03).
- `GET /festivals/mine?page=&pageSize=` — `PagedResult<FestivalSummaryResponse>`, Organizer only, any status. `OrganizerFestivalsPage` (new 2026-12-03).
- `POST /festivals` — `{title}` → `FestivalIdResponse`. `OrganizerFestivalsPage` (new 2026-12-03).
- `POST /festivals/{id}/events` — `{eventId}` → `204`. `OrganizerFestivalsPage` (new 2026-12-03).
- `POST /bookings` — `{eventId,items,promoCode?}` → `ReserveResponse`. `EventDetailPage` (step 2 of 5).
- `GET /bookings/mine` — `BookingSummary[]`. `BookingsPage`.
- `GET /bookings/{id}` — `BookingDetail`. `BookingDetailPage`, polled again after every pay attempt and on countdown expiry.
- `POST /bookings/{id}/pay` — `{providerFamily,providerToken,idempotencyKey}` → `PayResponse`. `BookingDetailPage` (steps 3-4 of 5); Booking is the saga orchestrator, so this is the only payment call the frontend ever makes — Payment's own endpoints are `/api/internal/*` and never Gateway-routed.
- `GET /payment-methods` — `PaymentMethod[]`, public. `BookingDetailPage`.
- `POST /bookings/{id}/cancel` — `{reason}` → `CancelResponse`. `BookingDetailPage` (added 2026-12-03). Shown for `Reserved`/`Issued` only, matching `BookingFacade.CancelAsync`'s allowed source statuses.
- `POST /tickets/{code}/scan` — no body → `ScanResponse`. `TicketScanPage` (added 2026-12-03), Organizer/Administrator only.
- `GET`/`PUT /notifications/preferences` — `PreferencesResponse` / `{smsEnabled,pushEnabled,phoneNumber?}` → `PreferencesResponse`. `PreferencesPage` (added 2026-12-03), any authenticated role.
- `GET /notifications/mine?page=` — `PagedResult<NotificationSummary>`. `NotificationsPage` (added 2026-12-05, derived requirement), any authenticated role; opening the page also fires `POST /notifications/mine/mark-all-read` (no body, `204`) once the list loads.
- `GET /notifications/mine/unread-count` — `UnreadCountResponse`. `NavSession`, polled every 30s for the nav badge.
- `POST /promo-codes` — `CreatePromoCodeRequest` → `PromoCodeIdResponse`. `PromoCodesPage` (added 2026-12-03), Organizer/Administrator.
- `GET /promo-codes?eventId=` — `PromoCodeResponse[]` (bare array, not `PagedResult`). `PromoCodesPage`.
- `GET /events/mine?page=&pageSize=` — `PagedResult<MyEventSummaryResponse>`, Organizer only. `OrganizerEventsPage`, `ReportsPage`'s event picker.
- `POST /events` — `CreateEventRequest` (title/description/venue/schedule/category/city/admissionMode/ticketTypes[]) → `EventIdResponse`. `EventFormPage` (create mode).
- `PUT /events/{id}` — `UpdateEventRequest` (no `ticketTypes` — fixed at creation). `EventFormPage` (edit mode).
- `POST /events/{id}/publish` — no body, `204`. `OrganizerEventsPage`.
- `POST /events/{id}/cancel` — `{reason}`, `204`. `OrganizerEventsPage` (inline reason prompt on a Published row).
- `POST /events/{id}/clone` — `{newStartsAt,newEndsAt}` → `EventIdResponse` (new Draft). `OrganizerEventsPage` (inline date prompt, any row).
- `GET /reports/sales?eventId=&format=` / `GET /reports/attendance?eventId=&format=` — binary file download (`Content-Disposition: attachment`), not JSON — `ReportsPage` renders these as plain `<a href>` downloads rather than `apiClient` calls, since the browser's native same-origin navigation already attaches the session cookie and triggers the download.
- `GET /admin/users?search=` — `UserSearchResult[]`, Administrator only. `AdminPage`.
- `POST /admin/users/{id}/approve-organizer` — no body, `204`. `AdminPage`.

`src/api/client.ts`'s transport contract (correlation IDs, single-serialized-refresh-on-401, idempotency-key opt-in, 5xx-only GET retry) is now exercised by every call above, plus one addition: every request whose method is not GET/HEAD/OPTIONS now carries an `X-Csrf-Token` header, read from the `eb_csrf` cookie via `withCsrfHeader`/`getCookie` (exported from `client.ts` and reused by `session.tsx`'s direct bootstrap `fetch`, the only other HTTP call site in the app). `getCookie` must `decodeURIComponent` the raw `document.cookie` value — the backend's `CsrfProtectionMiddleware` compares against ASP.NET Core's already-decoded `Request.Cookies` value, so sending the raw percent-encoded string (as a cookie jar/`Set-Cookie` header shows it) does not match and is silently rejected.

## Important services

- `RouteGuard` — shows `Loading` while `role === "loading"` (session bootstrap in flight), redirects to `/login` when `role === null`, to `/` when the current role isn't in the route's `allow` list. Purely presentational; every route it guards still depends on server-side authorization.
- `SessionProvider`/`useSession` — bootstraps `role`/`userId` on mount via a direct `fetch` to `/auth/refresh` (bypassing `apiClient` to avoid nested refresh-retry logic), not via `apiClient`.
- `ReservationCountdown` — ticks every second off `Date.parse(expiresAt) - Date.now()`, calls `onExpired` once at zero; wired into `BookingDetailPage` to re-fetch booking state on expiry.
- `TicketCard` — renders a real scannable QR code (via `react-qr-code` — user-approved dependency addition, see Build and deploy configuration below) from a ticket's `qrCode`, plus the monospace fallback text alongside it for screen readers, a failed scan, or a support call. Both the accessible-fallback and scannable-image requirements (FR/NFR per 05-frontend-specification.md) are now met.
- `RequestState` components — used by every page for loading/empty/error/success states.
- `NotificationsPage` (added 2026-12-05) — the in-app notification inbox; paginated list (`PagedResult<NotificationSummary>`), read notifications stay listed, dimmed, as history; opening the page auto-marks everything currently shown as read. Body text runs through a presentational-only `NotificationBody` that wraps any `TKT-...` ticket code as inline `code` (redesign report finding #9's non-backend half); it does not and cannot link to the booking — `NotificationDelivery` has no persisted `bookingId` (see Notification & Reporting's own component doc), so that part of finding #9 stays deferred backend work.
- `useUnreadNotificationCount` (new 2026-12-05, extracted from `NavSession`) — polls `GET /notifications/mine/unread-count` every 30s while logged in; a failed poll is swallowed (badge is a convenience, never blocks the rest of the nav). Now feeds the Notifications nav-link badge directly rather than `NavSession`'s own session-area link.
- `WorkspaceMenu`/`RowMenu` (new 2026-12-05) — the same click-outside/Escape-to-close popover pattern, parameterized once for nav links (role-gated) and once for arbitrary per-row actions (`OrganizerEventsPage`'s Promo codes/Clone).
- `BookingSteps` (new 2026-12-05) — pure presentation, maps `BookingDetail.status` to a position in Reserve/Pay/Issued; renders nothing for `Expired`/`Cancelled`/`Refunded` (those already get their own `ErrorState`).

Not implemented (explicit scope decision, not a gap): the admin dashboard (Slice G, next), SMS/push preference UI, promo-code entry UI (the `/bookings` request contract supports `promoCode` but no page collects one yet), Lighthouse/accessibility measurement (deferred per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md)), seat-map UI for `NumberedSeats` admission mode (the dropdown exists on `EventFormPage`; optional seating itself is explicitly deferred per the roadmap).

## Build and deploy configuration

- `package.json` scripts: `dev` (Vite dev server), `build` (`tsc -b && vite build`), `preview`.
- `.env.example` documents `VITE_GATEWAY_BASE_URL`; `.env.local` is git-ignored.
- `nginx.conf`: serves the Vite `dist/` output, `try_files ... /index.html` SPA fallback, `location /api/` reverse-proxies to `http://api-gateway:8080/api/` inside the Compose network, `GET /health` returns a static 200 (healthcheck uses `http://127.0.0.1:8080/health` explicitly — Alpine/musl `wget "localhost"` resolves IPv6 first and nginx only binds IPv4), long-cache headers for static assets.
- `Dockerfile`: multi-stage, `node:22-alpine` build / `nginx:1.27-alpine` runtime, build context is `src/Frontend` itself.
- Verified: `npm run build` (`tsc -b && vite build`) succeeds with zero TypeScript errors; `docker compose up -d --build frontend` reaches `healthy`; manual smoke test through the live Compose stack (register → login → browse events → reserve → pay with a simulated provider token → see Issued tickets with fallback codes) succeeds end-to-end.
- CSS (`src/index.css`): form/list/ticket-card layout added without fixed pixel widths below the container, so pages stay usable at 360px (FR/NFR per 05-frontend-specification.md "usable at 360px").

## Runtime status and update log

- 2026-12-05 — Follow-up fix after the redesign below: user feedback that the page "doesn't fill all the
  screen" (centered with large vertical strips of empty margin at common desktop widths). The content
  column width was hardcoded to `920px` in three places (`#root`, `.app-nav`, `section`); replaced with
  one shared `--container-max` token raised to `1320px`. Verified: `tsc`/`vite build` clean,
  `docker compose build frontend` + `up -d` reached `healthy`, confirmed `1320px` present in the served
  built CSS via the live Compose stack.
- 2026-12-05 — Complete frontend redesign per `docs/redesign/redesign-report.md` (a UI audit, not
  approved decisions — see that file's own framing), covering all four of its suggested phases in one
  pass:
  - **Phase 1 (tokens/shared primitives, findings #1/#8/#13/#14/#16):** the form CSS (`label`/`input`/
    `select`/`textarea`/`.hint`) was scoped to `form X`, but almost nothing in the app wraps its controls
    in a literal `<form>` (filters, quantity/promo/payment-method/cancel-reason fields, report/festival
    pickers, clone dialogs) — every one of those is already wrapped in `.field`, so the selectors moved
    to `.field X` instead (one exception, `EventDetailPage`'s ticket-quantity input, got a `.field`
    wrapper added rather than a new selector). Added a separate `--link` token (darker amber, ~4.5:1 on
    `--paper`) for body-text links, leaving `--accent` for button/badge backgrounds unchanged (finding
    #16 — the old shared value was ~3.1:1, below WCAG AA for normal text). `.btn-primary:disabled` now
    uses a dedicated stub-toned style instead of flat `opacity: 0.55` on the bright accent (finding #14).
    `.state-empty`/`.state-loading` got distinct dashed/pulsing treatment (previously identical to the
    plain `.state` box). `EventsListPage`/`FestivalsListPage`/`NotificationsPage`'s pagers now only
    render when there's more than one page (finding #13). Added `src/utils/formatDate.ts`
    (`formatDateTime`/`formatDate`, fixed `Intl.DateTimeFormat` options) and replaced all 9 previously
    inconsistent inline `toLocaleString`/`toLocaleDateString` call sites across 7 files (finding #8).
  - **Phase 2 (app shell, finding #2):** collapsed the Organizer/Administrator-only nav links (up to 9
    total links, wrapping to two rows on desktop) into one `WorkspaceMenu` popover, added a `.nav-toggle`
    mobile collapse below 640px, switched every nav link to `NavLink` for `aria-current`/`.active`
    styling, and moved the Notifications link out of the session area into the main nav list so it gets
    the same treatment as every other item instead of an unscoped `a` color.
  - **Phase 3 (attendee journey, findings #3/#5/#9):** `TicketsPage` now shows each group's event title
    (`BookingSummary.eventTitle`, already fetched but previously discarded) and each ticket's type name
    (a new client-side fetch of the already-public `GET /events/{id}`, no backend change) instead of
    `Booking f7ff66e3`; `BookingDetailPage` does the same for its header and ticket cards, adds a
    `BookingSteps` Reserve/Pay/Issued indicator, and — a real gap found during this pass, not just a
    style issue — gained the `status === "Paid"` rendering branch it was missing entirely (a `Paid`
    booking previously rendered an empty body); `NotificationsPage` wraps embedded `TKT-...` codes as
    inline `code` (the non-backend half of finding #9 — linking to the booking itself needs a backend
    `bookingId` column that doesn't exist yet, left deferred). Also added the confirmed client-side
    past-event filter to `EventsListPage` (**derived/proposed decision**, confirmed with the user rather
    than silently resolved: hides events whose `endsAt` has passed; pagination counts still reflect the
    server's unfiltered result set, a known limitation of a presentation-only filter).
  - **Phase 4 (organizer/admin, findings #7/#10):** `EventFormPage`'s City/Category, Starts-at/Ends-at,
    and each ticket type's Price/Quantity and Sales-start/Sales-end now sit in a 2-column `.field-grid`
    instead of one long single-column stack. `OrganizerEventsPage`'s up-to-4-mixed-style row actions
    collapsed to the primary state action (Edit/Publish or Cancel) plus one `RowMenu` popover for Promo
    codes/Clone; the Clone/Cancel inline expansions now render inside a bordered `.row-action-panel`
    instead of a bare unstyled `.field` stack.
  - **Explicitly out of scope** (left for the report's own "Separate" list, need backend/API work):
    admin approval queue, on-screen report summaries, event imagery, and linking a notification to its
    booking.
  - Verified: `npx tsc --noEmit` and `npm run build` both clean; `docker compose build frontend` +
    `up -d frontend` reached `healthy`; confirmed the rebuilt image serves the new CSS classes/tokens via
    the live Compose stack. **Not verified:** no browser-automation tool was available this session, so
    the redesign was not visually re-inspected against the report's own screenshots in an actual
    rendered browser (light/dark, 1280px/375px) — the same caveat as several earlier entries in this
    log. A real visual/responsive walkthrough against `docs/redesign/screenshots/` is still owed before
    this can be called fully done.
- 2026-12-05 — Added the in-app notification inbox (derived requirement, not in the source spec):
  `NotificationsPage` at `/notifications`, and an unread-count badge in `NavSession` polled every 30s.
  Live-verified against the running Compose stack: a fresh registration's welcome notification shows up
  unread via the backend's `GET /notifications/mine`; marking read clears the unread count while the
  item stays listed, dimmed; a notification belonging to a different user correctly 403s.
- 2026-12-05 — Frontend-side fixes from `docs/full-functional-test.md`'s manual pass: `PreferencesPage`
  now blocks "Save" client-side when SMS is enabled with no phone number, matching the backend's new
  `400` (minor issue #2); `BookingsPage` shows each booking's event title (`BookingSummary.eventTitle`,
  resolved server-side) instead of a truncated booking ID (minor issue #4); `EventFormPage` and
  `PromoCodesPage` now compare the fetched event's `ownerId` against the signed-in user before rendering
  the form, showing a forbidden state immediately for another organizer's event instead of a
  usable-looking form that only failed on submit (minor issue #5).
- 2026-12-03 — Implemented FR-10 (festivals), previously entirely unimplemented in the UI despite a
  working create-only backend. Added `FestivalsListPage`/`FestivalDetailPage` (public) and
  `OrganizerFestivalsPage` (Organizer-only, create + add-event), backed by three new Catalog & Identity
  read endpoints added in the same change set (see `docs/components/catalog-identity-service.md`'s
  matching entry). **Scope limitation, stated explicitly rather than silently narrowed:** booking a
  festival "as one unit" is an open question not resolved anywhere in the spec
  (`16-open-questions-and-assumptions.md`) — `FestivalDetailPage` says so directly ("Tickets are booked
  per event below") and links each child event to the existing, unchanged single-event booking flow.
  No unified festival checkout, capacity, or cancellation-cascade UI was built. Live-verified against
  the running stack: created a festival, added two Published events, confirmed it appears in both the
  owner's `/organizer/festivals` and the public `/festivals` list/detail with correctly aggregated
  schedule and price range; created a second, Draft-only festival and confirmed it is excluded from the
  public list/detail while remaining visible to its owner.
- 2026-12-03 — Browser-verification follow-up: `POST`/`GET /api/promo-codes` existed server-side
  (Organizer/Administrator, ownership-checked against Catalog) with no frontend caller — the last
  of the frontend-coverage gaps from this follow-up pass. Added `PromoCodesPage.tsx` at
  `/organizer/events/:eventId/promo-codes`, linked from a new "Promo codes" button on each
  `OrganizerEventsPage.tsx` row; lists existing codes (code, discount, validity window,
  consumed/max uses) and a create form toggling between percentage and fixed-amount fields.
  Live-verified the full loop against the running stack: created a 15%-off code
  (`consumedUses: 0`), reserved and paid for a ticket on that event using the code via
  `EventDetailPage`'s promo input (Slice 5), re-listed the code and confirmed `consumedUses: 1`.
- 2026-12-03 — Browser-verification follow-up: `GET`/`PUT /api/notifications/preferences` existed
  server-side with no frontend caller; `/settings` didn't exist at all (no route, no page, no nav
  link). Added `PreferencesPage.tsx` at `/settings` for any authenticated role, with a universally
  visible "Settings" nav link next to "My tickets". Email is read-only (mandatory per CLAUDE.md,
  and `UpdatePreferencesRequest` has no email fields); SMS/push checkboxes plus a phone-number field.
  Live-verified via curl: a `PUT` enabling SMS/push and setting a phone number round-trips correctly
  on a subsequent `GET`.
- 2026-12-03 — Browser-verification follow-up: `POST /api/tickets/{code}/scan` existed server-side
  (Organizer/Administrator-gated, "a scan succeeds only once" per CLAUDE.md) with no frontend caller.
  Added `TicketScanPage.tsx` at `/organizer/scan` — manual code-entry only, no camera integration
  (out of scope); the input re-focuses after every scan for rapid door-side entry. Live-verified via
  curl against the running stack: scanning a freshly issued ticket's code succeeds (`status: "Used"`);
  scanning the same code again correctly returns `409 conflict` ("only an Issued ticket can be
  scanned") rather than a silent no-op. Note for future verification attempts: a bodyless `curl -X
  POST` sends no `Content-Length` header, which nginx's `/api/` proxy rejects with a bare `400` before
  it ever reaches the gateway — not a product bug, just a curl quirk (real browser `fetch()` calls
  always set `Content-Length`); pass `-d ''` when curl-testing any POST with no JSON body.
- 2026-12-03 — Browser-verification follow-up: `POST /api/bookings/{id}/cancel` existed server-side
  (full saga behind it — release inventory or refund via the original payment method, then enqueue
  the notification) with no frontend caller at all. Added a "Cancel booking" action to
  `BookingDetailPage.tsx`, shown for `Reserved`/`Issued` bookings, with an optional reason input,
  following the same action/error/reload pattern already used by `OrganizerEventsPage.tsx`'s event
  cancellation. Live-verified via curl against the running stack: cancelling a `Reserved` booking
  reaches `Cancelled`; cancelling a paid `Issued` booking reaches `Refunded` with its ticket(s) set to
  `Cancelled` (the saga's refund path) — in both cases the action correctly disappears once the status
  leaves `Reserved`/`Issued`.
- 2026-12-03 — Browser-verification follow-up: `EventDetailPage.tsx` never sent `promoCode` on
  reserve despite `ReserveRequest.promoCode?` already existing and Booking correctly threading it
  through once sent (see `docs/components/booking-service.md`'s matching 2026-12-03 curl-verified
  entry). Added a "Promo code (optional)" input shown alongside the estimated-total line.
- 2026-12-03 — Browser-verification follow-up: Administrator could not reach or usefully use Reports
  (`RoleNavLinks()` only showed the `/reports` link to Organizers, even though the route itself always
  allowed Administrator; `ReportsPage.tsx`'s event picker was sourced solely from the Organizer-owned
  `/events/mine`, empty for an Administrator who owns no events — the backend report handlers already
  bypass the ownership check for Administrator callers). Fixed: the nav link now shows for both roles;
  `ReportsPage` branches its event-fetch source on role (Administrator → the public `/events` list,
  Organizer → `/events/mine`, unchanged). Known limitation: the public list only has Published events,
  so an Administrator can't report on a Draft/Cancelled event through this picker — accepted for now,
  a separate backend endpoint to show admins all statuses is a deliberate future follow-up, not done
  here. Live-verified: logged in as the seed Administrator, fetched `/events` (13 published events),
  downloaded a sales report (CSV) for one via the ownership-bypassed `/reports/sales` endpoint — `200`.
  Also added a catch-all `<Route path="*">` (`NotFoundPage.tsx`) — unknown URLs previously rendered
  the header/nav with a blank `<main>`; confirmed nginx's SPA fallback still serves `index.html` (200)
  for an arbitrary unknown path so the client-side router's new route actually gets a chance to run,
  but the rendered result wasn't visually inspected in a browser this session (no browser-automation
  tool available here — same caveat as the other visual-inspection notes in this log).
- 2026-12-03 — Browser-verification follow-up (first real browser walkthrough of this app, done by
  a separate Claude Desktop session against the running Compose stack —
  `docs/backend-frontend-coverage-verification.md`): fixed `EventsListPage.tsx`, which previously sent
  only `search` (matched against `Title` only) despite its placeholder promising category/city
  filtering, and discarded `PagedResult.page/pageSize/totalCount` entirely so only the first 20 events
  could ever show. Added separate `category`/`city` inputs and a Previous/Next pager; see
  catalog-identity-service.md's matching entry for the backend fuzzy-match half of this fix.
- 2026-12-02 — Must-have vertical slice implemented and smoke-tested end-to-end through Docker Compose: registration/login, event browse/detail, 5-step reservation→payment→ticket flow, ticket/QR-fallback view. Session bootstrap added (`SessionProvider` now calls `/auth/refresh` on load instead of starting permanently signed-out). Discovered and fixed two backend bugs while verifying this flow against the real stack: a simulated-payment-token-format mismatch (frontend sent an unprefixed token; Payment's provider validators require a `tok_<family>_` prefix) and a Booking-service EF Core tracking bug causing every payment's ticket-issuance step to fail with a false `409` concurrency conflict (see [booking-service.md](booking-service.md) runtime log).
- Known gaps: no promo-code entry UI; no admin user deactivate/reactivate or platform statistics (explicitly deferred, see the Phase 10 follow-up plan's out-of-scope list); Lighthouse/accessibility scores not measured (out of scope this phase, per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md)).
- Deferred verification: automated frontend/E2E/accessibility/Lighthouse testing is out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md) and the frontend spec's "Verification scope". 360px usability and the five-step-flow step count were checked by code/CSS inspection, not a real viewport/Lighthouse run.
- 2026-12-03 — Fixed a logout/CSRF bug found during follow-up manual testing: `apiClient` never sent the `X-Csrf-Token` header the backend's double-submit CSRF middleware requires on unsafe methods, so logout was silently `403`'d (never reaching the server-side revoke/cookie-clear logic) and a stale session cookie then blocked the *next* login attempt too — the exact bug report was "logout, then log in as someone else, get a CSRF error." Fixed by adding `withCsrfHeader`/`getCookie` to `client.ts` (used by `request()` and the refresh-retry `fetch`) and wiring the same helper into `session.tsx`'s separate bootstrap `fetch`. Verified via curl against the live stack mimicking the exact browser semantics (decode the cookie before sending it as the header): logout now returns `204` and fully clears all three cookies; logging in as a different account immediately afterward, in the same cookie jar, now succeeds.
- 2026-12-03 — Visual design pass (follow-up user report: "the UI is almost missing"). Replaced the near-unstyled stylesheet and centered fixed-width "docs site" shell with the token set and class vocabulary documented above, and applied it across every existing page (`LoginPage`, `RegisterPage`, `EventsListPage`, `EventDetailPage`, `BookingsPage`, `BookingDetailPage`, `TicketsPage`, `TicketCard`, `ReportsPage`/`AdminPage` placeholders) plus the app shell (`App.tsx`, `NavSession.tsx`). Presentation-only: no API calls, routes, or component logic changed. Verified: `npm run build` (`tsc -b && vite build`) succeeds with zero TypeScript errors; `docker compose up -d --build frontend` reaches `healthy`; re-ran the full register→login→browse→reserve→pay→tickets curl flow against the live stack afterward with no functional regression. Not verified: no browser-automation tool was available in this session, so the redesign was not visually inspected in an actual rendered browser (DevTools/Lighthouse/360px-viewport screenshot) — only by code/CSS inspection and the unchanged-behavior functional test above. A real visual/responsive check is still owed before this can be called done.
- 2026-12-03 — Added the Organizer dashboard, closing the "organizer has no real functionality" gap from the Phase 10 follow-up report. New `src/features/organizer/` (`OrganizerEventsPage`, `EventFormPage`), a rewritten `ReportsPage` (event picker + CSV/PDF download links, replacing the placeholder), new `/organizer/events`, `/organizer/events/new`, `/organizer/events/:eventId/edit` routes (Organizer-only via `RouteGuard`), and role-conditional nav links (`RoleNavLinks` in `App.tsx`) so "My events"/"Reports"/"Admin" only render for the role that can use them. Consumes the new `GET /events/mine` (Slice D). `npm run build` succeeds with zero TypeScript errors. Verified against the live Compose stack by replaying the exact sequence the new UI performs (create Draft → edit via `PUT` → publish → clone → cancel with a reason → `/mine` reflects all four resulting rows with correct statuses); also found and documented a pre-existing, unrelated backend limitation while testing reports against a Cancelled event (see [notification-reporting-service.md](notification-reporting-service.md) known gaps) — not introduced by this slice, and reports for Draft/Published events are unaffected. Not verified: no browser-automation tool available this session, so the dashboard's actual rendering/interaction was not visually inspected (same caveat as the design-system entry above).
- 2026-12-03 — Added the Administrator dashboard, closing the last Phase 10 follow-up gap ("the admin role misses all the functionalities"). `AdminPage.tsx` now does a real email-substring search against `GET /admin/users` with an inline "Approve as organizer" action per unapproved result (optimistic local-state update on success, matching the plan's explicit scope: user search + approval only — deactivate/reactivate and platform statistics stay deferred). All seven Phase 10 follow-up slices (A-G) are now implemented and merged. `npm run build` succeeds with zero TypeScript errors. Verified against the live Compose stack: search-by-substring returns the right user; a too-short search is rejected (client-side guard plus the backend's real `400`); the exact search → approve → re-search sequence the UI performs was already proven end-to-end against the live stack while building the backend endpoint (see catalog-identity-service.md's 2026-12-03 entry) and reconfirmed here unchanged. Not verified: no browser-automation tool available this session — same visual-inspection caveat as the other Phase 10 frontend entries above; a real browser walkthrough of all seven slices together is still owed.
