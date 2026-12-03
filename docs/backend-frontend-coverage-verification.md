# Backend vs. Frontend Coverage: Browser Verification

Checks the claims in [backend-frontend-coverage.md](backend-frontend-coverage.md) against the running
Docker Compose app at `http://localhost:8080` (containers built after commit `3d06d00`), 2026-12-03.

Method: manual use of the UI as a new attendee, the seed Administrator and a newly approved
organizer. Frontend and backend source was read to explain or back up what the browser showed.

Legend: ✅ claim confirmed · ⚠️ claim confirmed but incomplete · ❗ discrepancy or new defect ·
⏭️ not verified

## Defects the coverage document does not mention

### ❗ 1. Event priced in USD is charged in EUR

- The event page shows `General Admission — 25.00 USD` and `Estimated total: 25.00 USD`.
- After paying, the booking shows `Payment confirmed — 25.00 EUR`, and *My bookings* shows `25.00 EUR`.
- The number is unchanged, so there is no conversion; only the currency label is replaced.
- Cause: `BookingFacade.cs:36` defines `DefaultCurrency = "EUR"` and passes it to every Payment quote
  (`BookingFacade.cs:177`), ignoring the currency stored on the booking items. The event form creates
  ticket types in `USD`.
- Affects the money invariant in `CLAUDE.md` (explicit, correct currency code).

![Event priced in USD](verification-screenshots/01-event-priced-usd.jpg)
![Same booking confirmed in EUR](verification-screenshots/02-payment-confirmed-eur.jpg)

### ❗ 2. Search box promises category and city search, but matches titles only

- The placeholder reads `Title, category, or city`.
- Searching `Chisinau` returns "No published events match your search", although a published event
  in Chisinau is listed. Searching by title (`Seed Community`) works.
- Cause: `EfEventRepository.cs:48` applies `search` to `Title` only. `category` and `city` are
  separate exact-match parameters (lines 36-43) that the UI never sends.
- The document's "only free-text `search` is exposed" is accurate, but it does not say that the UI
  tells users city and category search works.

![City search returns nothing](verification-screenshots/03-city-search-no-results.jpg)

## Smaller omissions

- ⚠️ **Event list has no pagination.** The UI sends neither `page` nor `pageSize`, so only the first
  20 results (the backend default) can be shown. Found in code; not reproduced in the browser.
- ⚠️ **Administrator has no Reports link.** The `/reports` route allows Administrators, but the
  navigation shows the link to Organizers only (`App.tsx`). Found in code. The page lists only the
  caller's own events, so an Administrator would probably find it empty.

## Items marked ✅ (used by the frontend)

| Feature | Result | Observed |
|---|---|---|
| Register | ✅ | Account created, redirected to `/login` |
| Login / logout | ✅ | Worked for attendee, organizer and seed Administrator |
| Browse / search events | ⚠️ | List and title search work; see defect 2 |
| Event detail | ✅ | Details, ticket types and estimated total shown |
| Reserve | ✅ | Booking `Reserved` with countdown starting near 10:00 |
| Payment methods | ✅ | Card, PayPal, BankTransfer listed |
| Pay | ⚠️ | Card payment reached `Issued`; wrong currency (defect 1). PayPal and BankTransfer not paid |
| My bookings / My tickets | ✅ | Booking listed; QR code and text fallback code shown |
| Admin user search and organizer approval | ✅ | Test user changed from Attendee to Organizer |
| Create event | ✅ | Draft created |
| Edit event | ✅ | Save succeeded; ticket types shown read-only |
| Publish / clone / cancel event | ✅ | Statuses changed as expected |
| My events | ✅ | Own events listed |
| Sales and attendance reports | ✅ | All four report/format combinations returned 200 with the right content type and `attachment`. Checked by in-page request; no file was saved or opened |
| Session refresh (`/auth/refresh`) | ⏭️ | Silent recovery after session expiry was not exercised |

## Items marked ❌ (no frontend UI)

All confirmed absent, both in the pages visited and by searching `src/Frontend/src`.

| Claim | Result | Observed |
|---|---|---|
| No festival create/browse UI | ✅ | No navigation link or form; `/festivals` renders an empty page |
| No booking-cancellation button | ✅ | Neither the `Reserved` nor the `Issued` booking page offers cancel |
| No ticket check-in/scanning UI | ✅ | Nothing in the organizer navigation, event rows or reports |
| No notification-preferences page | ✅ | No link; `/settings` renders an empty page |
| No promo-code field when reserving | ✅ | Event page has only quantity inputs and *Reserve tickets* |
| No organizer promo-code management | ✅ | No create or list screen anywhere |

Side observation: unknown URLs show only the header, with no "page not found" message.

## Admission-mode fix

✅ Confirmed. The create-event form has no "Numbered seats" option. It has no admission-mode selector
at all, which matches the document ("no longer offers the dropdown at all"). The server-side
rejection of `NumberedSeats` was not tested.

## Not verified

- 🚫 internal-only routes being unreachable through the Gateway.
- The refund path, which has no UI.
- Notification delivery.
- Mobile (360px) layout, which was outside this check.

## Test data left in the local database

- Accounts `verify.attendee.1203@example.com` and `verify.organizer.1203@example.com` (now an
  Organizer).
- One issued booking on *Seed Community Concert*.
- *Coverage Verification Event*: one copy `Cancelled`, one cloned copy still `Draft`.
