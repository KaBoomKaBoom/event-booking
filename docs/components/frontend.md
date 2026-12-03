# React Frontend

> **Status:** Must-have vertical slice implemented (roadmap phase 9): registration/login, event browse/detail, the five-step reservation→payment→tickets flow, and the attendee ticket/QR-fallback view are wired to real Gateway endpoints. Admin/reports pages remain out of scope for this slice (explicit scope decision). Update this document in the same change set as every frontend implementation change.

## Authoritative specification

See [frontend implementation specification](../implementation/05-frontend-specification.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [security specification](../implementation/11-security-specification.md).

## Architecture and ownership

Vite (`react-ts` template) at `src/Frontend/`, React 19 + TypeScript, React Router 7 (`react-router-dom`). Folder structure matches the proposed layout in [05-frontend-specification.md](../implementation/05-frontend-specification.md):

- `src/app/` — `App.tsx` (root bootstrap + `BrowserRouter` + route table), `RouteGuard.tsx` (client-side role gating; presentation only, never an authorization boundary — shows a loading state while the session bootstrap is in flight), `NavSession.tsx` (login/register links when signed out; "Signed in (role)" + logout when signed in).
- `src/features/auth/` — `LoginPage.tsx`, `RegisterPage.tsx`.
- `src/features/events/` — `EventsListPage.tsx` (search, loading/empty/error states), `EventDetailPage.tsx` (per-ticket-type quantity inputs, max 6 per CLAUDE.md, reserve action).
- `src/features/bookings/` — `BookingsPage.tsx` (the signed-in user's bookings), `BookingDetailPage.tsx` (steps 3-5: countdown while `Reserved`, pay, confirmation/tickets).
- `src/features/tickets/` — `TicketsPage.tsx` (all Issued/Used tickets across the user's bookings), `TicketCard.tsx` (shared QR-fallback rendering).
- `src/features/reports/`, `src/features/admin/` — unchanged placeholders; explicitly out of scope for this slice.
- `src/api/` — `types.ts` (flat decimal+currency fields matching the real backend JSON; no nested `Money` type), `client.ts` (typed fetch wrapper, unchanged transport contract).
- `src/components/` — `RequestState.tsx`, `ReservationCountdown.tsx` — now wired to real pages.
- `src/state/` — `session.tsx` (`SessionProvider`/`useSession`; bootstraps on mount via `POST /api/auth/refresh` against the Gateway directly, since there is no `GET /api/auth/session` endpoint; `role` is `"loading" | ClientRole | null` so `RouteGuard` can distinguish "still checking" from "signed out").
- `src/validation/` — unchanged.
- `src/accessibility/` — unchanged.

The frontend calls only `import.meta.env.VITE_GATEWAY_BASE_URL` (default `/api`); it has no direct dependency on any service or database. No authentication token is ever read, stored, or referenced in TypeScript — cookies are opaque to this code by design.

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
| `BookingSummary` | `{bookingId,eventId,status,total: number\|null,currency: string\|null,expiresAt}` | A plain array from `GET /bookings/mine`, not paginated. |
| `TicketSummary` | `{ticketId,ticketTypeId,qrCode,status}` | Part of `BookingDetail.tickets`. |
| `BookingDetail` | `{bookingId,eventId,status,paymentStatus,total,currency,expiresAt,tickets}` | `total`/`currency`/`tickets` are `null`/empty until paid/issued. |
| `PaymentMethod` | `{family,displayName}` | From `GET /payment-methods`; values: Card, PayPal, BankTransfer. |

No client-side persistent entity/store exists; `SessionProvider` holds only an in-memory `role`/`userId` for UI shaping, re-derived from the server on every page load via `/auth/refresh`.

## API endpoint reference

Real calls made by this slice, all through the Gateway (`VITE_GATEWAY_BASE_URL`, default `/api`):

- `POST /auth/register` — `{email,password,displayName}` → `RegisterResponse`. `RegisterPage`.
- `POST /auth/login` — `{email,password}` → `LoginResponse`; sets session/refresh/csrf cookies server-side. `LoginPage`.
- `POST /auth/refresh` — no body → `LoginResponse` or `401`; used for session bootstrap on every app load (no session-read endpoint exists). `SessionProvider`.
- `POST /auth/logout` — 204. `NavSession`.
- `GET /events?search=` — `PagedResult<EventSummaryResponse>`, public. `EventsListPage`.
- `GET /events/{id}` — `EventDetailResponse`, public. `EventDetailPage`.
- `POST /bookings` — `{eventId,items,promoCode?}` → `ReserveResponse`. `EventDetailPage` (step 2 of 5).
- `GET /bookings/mine` — `BookingSummary[]`. `BookingsPage`.
- `GET /bookings/{id}` — `BookingDetail`. `BookingDetailPage`, polled again after every pay attempt and on countdown expiry.
- `POST /bookings/{id}/pay` — `{providerFamily,providerToken,idempotencyKey}` → `PayResponse`. `BookingDetailPage` (steps 3-4 of 5); Booking is the saga orchestrator, so this is the only payment call the frontend ever makes — Payment's own endpoints are `/api/internal/*` and never Gateway-routed.
- `GET /payment-methods` — `PaymentMethod[]`, public. `BookingDetailPage`.

`src/api/client.ts`'s transport contract (correlation IDs, single-serialized-refresh-on-401, idempotency-key opt-in, 5xx-only GET retry) is now exercised by every call above, plus one addition: every request whose method is not GET/HEAD/OPTIONS now carries an `X-Csrf-Token` header, read from the `eb_csrf` cookie via `withCsrfHeader`/`getCookie` (exported from `client.ts` and reused by `session.tsx`'s direct bootstrap `fetch`, the only other HTTP call site in the app). `getCookie` must `decodeURIComponent` the raw `document.cookie` value — the backend's `CsrfProtectionMiddleware` compares against ASP.NET Core's already-decoded `Request.Cookies` value, so sending the raw percent-encoded string (as a cookie jar/`Set-Cookie` header shows it) does not match and is silently rejected.

## Important services

- `RouteGuard` — shows `Loading` while `role === "loading"` (session bootstrap in flight), redirects to `/login` when `role === null`, to `/` when the current role isn't in the route's `allow` list. Purely presentational; every route it guards still depends on server-side authorization.
- `SessionProvider`/`useSession` — bootstraps `role`/`userId` on mount via a direct `fetch` to `/auth/refresh` (bypassing `apiClient` to avoid nested refresh-retry logic), not via `apiClient`.
- `ReservationCountdown` — ticks every second off `Date.parse(expiresAt) - Date.now()`, calls `onExpired` once at zero; wired into `BookingDetailPage` to re-fetch booking state on expiry.
- `TicketCard` — renders a ticket's `qrCode` as a prominent monospace fallback code. **Known gap**: no scannable QR/barcode is rendered (no QR-rendering library exists in the repo yet; adding one is a dependency decision requiring approval per CLAUDE.md, not made silently in this slice). The accessible fallback-code requirement (FR/NFR per 05-frontend-specification.md) is met; the optional scannable-image requirement is not.
- `RequestState` components — used by every page for loading/empty/error/success states.

Not implemented (explicit scope decision, not a gap): admin/reports pages, SMS/push preference UI, promo-code entry UI (the `/bookings` request contract supports `promoCode` but no page collects one yet), Lighthouse/accessibility measurement (deferred per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md)).

## Build and deploy configuration

- `package.json` scripts: `dev` (Vite dev server), `build` (`tsc -b && vite build`), `preview`.
- `.env.example` documents `VITE_GATEWAY_BASE_URL`; `.env.local` is git-ignored.
- `nginx.conf`: serves the Vite `dist/` output, `try_files ... /index.html` SPA fallback, `location /api/` reverse-proxies to `http://api-gateway:8080/api/` inside the Compose network, `GET /health` returns a static 200 (healthcheck uses `http://127.0.0.1:8080/health` explicitly — Alpine/musl `wget "localhost"` resolves IPv6 first and nginx only binds IPv4), long-cache headers for static assets.
- `Dockerfile`: multi-stage, `node:22-alpine` build / `nginx:1.27-alpine` runtime, build context is `src/Frontend` itself.
- Verified: `npm run build` (`tsc -b && vite build`) succeeds with zero TypeScript errors; `docker compose up -d --build frontend` reaches `healthy`; manual smoke test through the live Compose stack (register → login → browse events → reserve → pay with a simulated provider token → see Issued tickets with fallback codes) succeeds end-to-end.
- CSS (`src/index.css`): form/list/ticket-card layout added without fixed pixel widths below the container, so pages stay usable at 360px (FR/NFR per 05-frontend-specification.md "usable at 360px").

## Runtime status and update log

- 2026-12-02 — Must-have vertical slice implemented and smoke-tested end-to-end through Docker Compose: registration/login, event browse/detail, 5-step reservation→payment→ticket flow, ticket/QR-fallback view. Session bootstrap added (`SessionProvider` now calls `/auth/refresh` on load instead of starting permanently signed-out). Discovered and fixed two backend bugs while verifying this flow against the real stack: a simulated-payment-token-format mismatch (frontend sent an unprefixed token; Payment's provider validators require a `tok_<family>_` prefix) and a Booking-service EF Core tracking bug causing every payment's ticket-issuance step to fail with a false `409` concurrency conflict (see [booking-service.md](booking-service.md) runtime log).
- Known gaps: no scannable QR/barcode image (fallback code only); no promo-code entry UI; admin/reports pages remain placeholders; Lighthouse/accessibility scores not measured (out of scope this phase, per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md)).
- Deferred verification: automated frontend/E2E/accessibility/Lighthouse testing is out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md) and the frontend spec's "Verification scope". 360px usability and the five-step-flow step count were checked by code/CSS inspection, not a real viewport/Lighthouse run.
- 2026-12-03 — Fixed a logout/CSRF bug found during follow-up manual testing: `apiClient` never sent the `X-Csrf-Token` header the backend's double-submit CSRF middleware requires on unsafe methods, so logout was silently `403`'d (never reaching the server-side revoke/cookie-clear logic) and a stale session cookie then blocked the *next* login attempt too — the exact bug report was "logout, then log in as someone else, get a CSRF error." Fixed by adding `withCsrfHeader`/`getCookie` to `client.ts` (used by `request()` and the refresh-retry `fetch`) and wiring the same helper into `session.tsx`'s separate bootstrap `fetch`. Verified via curl against the live stack mimicking the exact browser semantics (decode the cookie before sending it as the header): logout now returns `204` and fully clears all three cookies; logging in as a different account immediately afterward, in the same cookie jar, now succeeds.
