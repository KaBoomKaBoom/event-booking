# React Frontend

> **Status:** Repository skeleton only (roadmap phase 2). Routing, folder structure, and a typed API client exist; no page is wired to a real backend call yet (no backend endpoint exists either). Update this document in the same change set as every frontend implementation change.

## Authoritative specification

See [frontend implementation specification](../implementation/05-frontend-specification.md), [component documentation standard](../implementation/18-component-documentation-standard.md), and [security specification](../implementation/11-security-specification.md).

## Architecture and ownership

Scaffolded with Vite (`react-ts` template) at `src/Frontend/`, React 19 + TypeScript, React Router 7 (`react-router-dom`). Folder structure matches the proposed layout in [05-frontend-specification.md](../implementation/05-frontend-specification.md):

- `src/app/` — `App.tsx` (root bootstrap + `BrowserRouter` + route table) and `RouteGuard.tsx` (client-side role gating; presentation only, never an authorization boundary).
- `src/features/{auth,events,bookings,tickets,reports,admin}/` — one placeholder page component per feature, each explicitly labeled "not implemented yet" in its rendered output and a code comment pointing at the FR it will cover.
- `src/api/` — `types.ts` (`ProblemResponse`, `PagedResult<T>`, `Money`, `BookingStatus`, `EventSummary`/`EventDetail`, `BookingSummary`, `TicketSummary`) and `client.ts` (typed fetch wrapper).
- `src/components/` — `RequestState.tsx` (`Loading`/`EmptyState`/`ErrorState`/`SuccessPanel`) and `ReservationCountdown.tsx` (server-`expiresAt`-driven countdown).
- `src/state/` — `session.tsx` (`SessionProvider`/`useSession`; role is `null` until a real `/api/auth/session` call exists — currently nothing ever sets it, so every `RouteGuard`-protected route redirects to `/login`).
- `src/validation/` — `fieldRules.ts` (client-side email/password/required-field checks mirroring server rules; server remains authoritative).
- `src/accessibility/` — `VisuallyHidden.tsx`.

The frontend calls only `import.meta.env.VITE_GATEWAY_BASE_URL` (default `/api`); it has no direct dependency on any service or database. No authentication token is ever read, stored, or referenced in TypeScript — cookies are opaque to this code by design.

## Entity definitions (TypeScript API models)

Defined in `src/api/types.ts`:

| Type | Shape | Notes |
|---|---|---|
| `ProblemResponse` | `type,title,status,code,detail,traceId,correlationId` | Mirrors the RFC 7807-style shape in 03-solution-structure-and-conventions.md. |
| `PagedResult<TItem>` | `items,page,pageSize,totalCount` | Shared pagination envelope. |
| `Money` | `amount,currency` | `amount` is a plain `number`; the server is authoritative for `decimal(18,2)` precision. |
| `BookingStatus` | union of `Reserved|Paid|Issued|Used|Expired|Cancelled|Refunded` | Mirrors FR-15. |
| `EventSummary`/`EventDetail` | id/title/category/city/startsAt/endsAt (+description/venue/ticketTypes) | No field is server-authoritative-only yet since nothing fetches real data. |
| `BookingSummary` | id/eventId/status/expiresAt/total | `expiresAt` is the sole source of truth for `ReservationCountdown`; the client never computes or extends it. |
| `TicketSummary` | id/bookingId/ticketTypeId/qrCode/fallbackCode/status | `fallbackCode` backs the accessible non-QR fallback requirement. |

No client-side persistent entity/store exists; `SessionProvider` holds only an in-memory `role` for UI shaping.

## API endpoint reference

No feature page calls a real endpoint yet (none exist on the backend). `src/api/client.ts` implements the transport contract that future calls will use:

- `apiClient.get/getRetryable/post/put(path, body?, options?)` — all requests set `credentials: "include"` (cookies only) and a fresh `X-Correlation-Id` per request (`crypto.randomUUID()`).
- `options.idempotencyKey` sets `Idempotency-Key`; omitted by default, so a caller must opt in explicitly for reservation/payment commands.
- On `401`, exactly one serialized refresh attempt (`POST /api/auth/refresh`, deduplicated across concurrent callers via a shared in-flight promise) is made before retrying the original request once; a second `401` is surfaced to the caller as an `ApiError`.
- Non-2xx responses throw `ApiError` built from the parsed `ProblemResponse` body (or a synthesized one if the body isn't JSON).
- `getRetryable` retries a GET exactly once, only on a `5xx` `ApiError` — never applied to POST/PUT.
- `204` responses resolve to `undefined` rather than attempting to parse a body.

## Important services

- `RouteGuard` — redirects to `/login` when `role` is `null`, to `/` when the current role isn't in the route's `allow` list. Purely presentational; every route it guards still depends on server-side authorization once real calls exist.
- `SessionProvider`/`useSession` — in-memory-only role state; not yet backed by any session-check call.
- `ReservationCountdown` — ticks every second off `Date.parse(expiresAt) - Date.now()`, calls `onExpired` once at zero; not yet wired to any booking page.
- `RequestState` components — used by every placeholder feature page today; intended to be the shared loading/empty/error/success primitives for all future data views.

Not implemented: refresh/logout call sites, report/export handling, QR rendering, Lighthouse/accessibility measurement (explicitly deferred per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md) and the frontend spec's "Verification scope").

## Build and deploy configuration

- `package.json` scripts: `dev` (Vite dev server), `build` (`tsc -b && vite build`), `preview`.
- `.env.example` documents `VITE_GATEWAY_BASE_URL`; `.env.local` is git-ignored.
- `nginx.conf`: serves the Vite `dist/` output, `try_files ... /index.html` SPA fallback, `location /api/` reverse-proxies to `http://api-gateway:8080/api/` inside the Compose network (so the browser only ever talks to the frontend's own origin), `GET /health` returns a static 200 for the Compose healthcheck, long-cache headers for static assets.
- `Dockerfile`: multi-stage, `node:22-alpine` build / `nginx:1.27-alpine` runtime, build context is `src/Frontend` itself (not the repository root, since the frontend has no .NET project references).
- Verified: `npm run build` (`tsc -b && vite build`) succeeds with zero TypeScript errors.

## Runtime status and update log

- 2026-12-02 — Skeleton created (roadmap phase 2): routing, feature folders, typed API client, shared UI-state primitives, nginx/Docker packaging. No FR fully implemented; this slice only establishes the structural contract FR-31 depends on and part of NFR-25 (five-step-flow scaffolding not yet built — only placeholder pages exist).
- Known gaps: no page performs a real API call; no login/session flow; no booking flow; no ticket/QR rendering; no report export; Lighthouse/accessibility scores not measured (out of scope this phase).
- Deferred verification: automated frontend/E2E/accessibility/Lighthouse testing is out of scope per [12-testing-and-quality.md](../implementation/12-testing-and-quality.md) and the frontend spec's "Verification scope".
