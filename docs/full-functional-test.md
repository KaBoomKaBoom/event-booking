# Full Functional Test of the Web App

Run on 2026-12-03 against `http://localhost:8080`, after the commits up to `216675e`.

Method: the real UI was driven mostly by in-page scripting (filling fields and clicking buttons), with
a few screenshots. Items marked *(API)* were called from the page directly. Source was read to
explain some results.

Legend: ✅ works · ❗ defect · ⚠️ minor issue

## Defects

| # | Defect | Observed |
|---|---|---|
| 1 | ❗ A reservation on a cancelled event can still be paid | Reserved, organizer cancelled the event, attendee paid: booking `Issued` with a ticket |
| 2 | ❗ Cancelling an event leaves its tickets valid | Bookings stayed `Issued`/`Used` with no refund; a ticket was admitted by *Scan tickets* after cancellation |
| 3 | ❗ Invalid or used-up promo code is accepted at reservation | `NOPE999` and an exhausted code both reserved; every payment then fails with `Payment quote is unavailable: ... 400 (Bad Request)`. The only way out is to cancel or wait |
| 4 | ❗ Attendance report never counts scans | `TicketsScanned` was 0 after a successful scan. Documented as a known gap in `AttendanceProjection.cs` |

![Unpayable booking after a bad promo code](verification-screenshots/04-bad-promo-unpayable.jpg)

## Minor issues

- ⚠️ Sales report lists ticket-type GUIDs instead of names and has no revenue column. A refunded VIP
  ticket still appeared to be counted as sold.
- ⚠️ SMS notifications can be enabled and saved with no phone number.
- ⚠️ Lockout message shows a raw ISO timestamp.
- ⚠️ *My bookings* shows only short booking IDs, no event names.
- ⚠️ The edit page and promo-code page open for another organizer's event. The promo page then shows
  "You do not own this event" under a usable-looking form. Saving an edit there was not attempted.
- ⚠️ Capacity error names the ticket type by GUID.
- ⚠️ The notification dead-letter queue holds 1 message. Its age and cause were not checked.

## What works

| Area | Checked |
|---|---|
| Accounts | ✅ Register, login, logout; weak password, duplicate email and wrong password rejected; lockout after repeated failures |
| Access control | ✅ Signed-out users sent to login; attendee redirected from organizer/admin pages; another organizer's sales report returns 403 *(API)*; missing CSRF token returns 403 *(API)*; only `eb_csrf` is readable by scripts; sampled internal routes return 404 *(API)* |
| Events | ✅ List, title search, city and category filters, detail, unknown-page 404 |
| Organizer events | ✅ Create with two ticket types, publish, cancel; numbered seats rejected *(API)* |
| Promo codes | ✅ Create percentage and fixed codes; duplicate and over-100% rejected; discounts and use counts correct |
| Festivals | ✅ Create, add event, public list and detail; disappears from the list after its only event is cancelled |
| Booking | ✅ Reserve with countdown; 6-ticket limit; capacity limit; unpaid booking becomes `Expired` |
| Payment | ✅ Card, PayPal and BankTransfer reach `Issued`, in USD |
| Cancellation | ✅ Reserved becomes `Cancelled`; paid becomes `Refunded` |
| Tickets and scanning | ✅ QR tickets listed; scan admits once; second scan and unknown code rejected |
| Reports | ✅ Sales and attendance, CSV and PDF, return 200 *(API; files not opened)* |
| Settings | ✅ Preferences save and persist |
| Admin | ✅ User search, Reports and Scan pages reachable |
| Notifications | ✅ Registration, ticket, cancellation and refund messages processed (service logs) |
| Rate limit | ✅ Burst of 115 requests: 429 returned once the limit was reached |
| Mobile | ✅ No horizontal scroll on the main attendee pages at 360px and 375px |

## Not tested

- Release of inventory after expiry, and how quickly expiry happens (an unpaid booking did show
  `Expired` when checked after its 10-minute hold).
- Silent session refresh after the 15-minute cookie expires.
- A declined payment: the UI always sends a valid simulated token.
- Event edit and clone (passed in the previous run), organizer pages on mobile, Lighthouse scores,
  broker or service outages, concurrency.

## Test data left in the local database

- `verify.second.1203b@example.com` and `verify.lock.1203b@example.com` accounts.
- Cancelled events *Full Test Event 1203b* and *Cancel Pay Test 1203b*, their bookings and promo codes.
- Festival *Fest 1203b*.
