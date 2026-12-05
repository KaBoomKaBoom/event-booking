# UI Walkthrough for a Complete Redesign

Captured 2026-12-05 from `http://localhost:8080` (commit `49cf794`) as a signed-out visitor,
Attendee, Organizer and Administrator.

This document describes the current UI. Observations and redesign directions are proposals, not
approved decisions.

## How to use this with Claude Code

Point Claude Code at this file and the `screenshots/` folder, and ask it to redesign one phase from
[Suggested order](#suggested-order) at a time. Source files are under `src/Frontend/src/`; the global
stylesheet is `index.css`.

## Constraints a redesign must keep

From `CLAUDE.md` and the implementation docs:

- React, TypeScript, Vite, served by nginx. A new UI framework or component library needs approval.
- The booking flow takes at most five steps and works at 360px width.
- Lighthouse performance at least 80 and accessibility at least 85.
- Loading, empty, validation, success, error and expiry states are all handled.
- The reservation countdown follows the server's expiry time.
- Tickets keep an accessible text fallback for the QR code.
- Client-side roles only shape presentation; authentication stays in HttpOnly cookies.
- The frontend calls only the Gateway. Features needing new API data are backend work too.
- `docs/components/frontend.md` is updated with the change.

## Current visual language

- Theme follows the system setting, light or dark, with an amber accent.
- System font for text; monospace for prices, countdowns and ticket codes.
- One centred column, 920px at most. Lists are rows with dividers; only tickets are cards.
- The stylesheet states the intent as "box office, not dashboard".

## Screen inventory

Desktop shots were taken at a 1280x900 viewport (saved downscaled), mobile at 375x812. Each shows the
visible viewport only, not the full page.

### Signed out

| Screen | Route | Screenshot |
|---|---|---|
| Event list | `/` | [anon-01](screenshots/anon-01-events.jpg) |
| Event detail | `/events/:id` | [anon-02](screenshots/anon-02-event-detail.jpg) |
| Festival list | `/festivals` | [anon-03](screenshots/anon-03-festivals.jpg) |
| Festival detail | `/festivals/:id` | [anon-04](screenshots/anon-04-festival-detail.jpg) |
| Log in | `/login` | [anon-05](screenshots/anon-05-login.jpg) |
| Register | `/register` | [anon-06](screenshots/anon-06-register.jpg) |
| Not found | any other | [anon-07](screenshots/anon-07-not-found.jpg) |

### Attendee

| Screen | Route | Screenshot |
|---|---|---|
| Event list | `/` | [attendee-01](screenshots/attendee-01-events.jpg) |
| Ticket selection | `/events/:id` | [attendee-02](screenshots/attendee-02-ticket-selection.jpg) |
| Reserved booking | `/bookings/:id` | [attendee-03](screenshots/attendee-03-booking-reserved.jpg) |
| Cancel form | `/bookings/:id` | [attendee-04](screenshots/attendee-04-cancel-form.jpg) |
| Issued booking | `/bookings/:id` | [attendee-05](screenshots/attendee-05-booking-issued.jpg) |
| My bookings | `/bookings` | [attendee-06](screenshots/attendee-06-my-bookings.jpg) |
| My tickets | `/tickets` | [attendee-07](screenshots/attendee-07-my-tickets.jpg) |
| Notifications | `/notifications` | [attendee-08](screenshots/attendee-08-notifications.jpg) |
| Settings | `/settings` | [attendee-09](screenshots/attendee-09-settings.jpg) |

### Organizer

| Screen | Route | Screenshot |
|---|---|---|
| My events | `/organizer/events` | [organizer-01](screenshots/organizer-01-my-events.jpg) |
| Create event | `/organizer/events/new` | [organizer-02](screenshots/organizer-02-create-event-top.jpg), [organizer-03](screenshots/organizer-03-create-event-ticket-types.jpg) |
| My festivals | `/organizer/festivals` | [organizer-04](screenshots/organizer-04-my-festivals.jpg) |
| Scan ticket | `/organizer/scan` | [organizer-05](screenshots/organizer-05-scan.jpg) |
| Reports | `/reports` | [organizer-06](screenshots/organizer-06-reports.jpg) |
| Edit event | `/organizer/events/:id/edit` | [organizer-07](screenshots/organizer-07-edit-event.jpg) |
| Promo codes | `/organizer/events/:id/promo-codes` | [organizer-08](screenshots/organizer-08-promo-codes.jpg) |
| Clone form | `/organizer/events` | [organizer-09](screenshots/organizer-09-clone-form.jpg) |

### Administrator

| Screen | Route | Screenshot |
|---|---|---|
| User search, empty | `/admin` | [admin-01](screenshots/admin-01-users-empty.jpg) |
| User search, results | `/admin` | [admin-02](screenshots/admin-02-users-results.jpg) |
| Reports | `/reports` | [admin-03](screenshots/admin-03-reports.jpg) |
| Scan ticket | `/organizer/scan` | [admin-04](screenshots/admin-04-scan.jpg) |

### Mobile and light theme

| Screen | Screenshot |
|---|---|
| Scan ticket (Administrator) | [mobile-01](screenshots/mobile-01-admin-scan.jpg) |
| Event list | [mobile-02](screenshots/mobile-02-events.jpg) |
| Event detail | [mobile-03](screenshots/mobile-03-event-detail.jpg) |
| My bookings | [mobile-04](screenshots/mobile-04-my-bookings.jpg) |
| My tickets | [mobile-05](screenshots/mobile-05-my-tickets.jpg) |
| Light: event list | [light-01](screenshots/light-01-events.jpg) |
| Light: my tickets | [light-02](screenshots/light-02-my-tickets.jpg) |

## Findings

### High priority

1. **Many controls are unstyled.** Event filters, ticket quantity, promo code, payment method, cancel
   reason, settings, report selectors, clone dates and the festival picker render as browser
   defaults with labels jammed against them. `index.css` styles inputs only inside a `form`
   (`form input`, `form label`), and these appear to sit outside one.
2. **Navigation does not scale.** It wraps to two rows for Organizer and Administrator on desktop.
   On mobile the header takes about a quarter of the first screen. Eight or nine links sit at one
   level with no current-page indicator.
3. **Tickets and bookings lack context.** *My tickets* groups by `Booking f7ff66e3`. Ticket cards show
   no event name, date, venue or ticket type, which an attendee needs at the door.
4. **Past events are still listed.** *Test Manual Event*, dated 12/4/2026, appeared on 12/5/2026.
   This is a product or backend question as much as a design one.
5. **The booking flow has no sense of progress.** The booking page shows no event name, line items or
   total before payment, only an ID, a countdown and a method selector.

### Medium priority

6. Event list and detail are plain text: no imagery, category tag, availability or visual hierarchy.
   Imagery would need a new backend field.
7. Long single-column forms (create event, promo codes) waste desktop width and push the submit
   button far down.
8. Dates are long and include seconds in places; there is no consistent format.
9. Notification text exposes raw ticket codes and has no link to the booking.
10. Organizer event rows offer up to four actions of mixed styles; *Clone* expands unstyled fields
    inside the row.
11. Administrator has no list of users awaiting approval, only email search. A queue would need an
    API.
12. Reports offers only downloads, with no on-screen summary. A summary would need an API.

### Low priority

13. Pager shows when there is only one page.
14. Disabled primary buttons look muddy in dark theme and can read as a different style.
15. *Not found* and sparse pages leave most of the screen empty.
16. Amber links on white in the light theme should be checked for contrast; it was not measured.

## Suggested order

| Phase | Scope | Findings |
|---|---|---|
| 1 | Design tokens and shared form controls, buttons, badges, state panels | 1, 8, 13, 14, 16 |
| 2 | App shell: role-aware navigation, mobile menu, active state | 2, 15 |
| 3 | Attendee journey: list, detail, booking, tickets | 3, 5, 6, 9 |
| 4 | Organizer and Administrator workspaces | 7, 10 |
| Separate | Needs backend or product decisions | 4, 11, 12, imagery in 6 |

## Not captured

- Loading, error and validation states, and reservation expiry.
- Scan results, promo-code list further down the page, and other content below the first viewport.
- Organizer pages on mobile; tablet widths; most screens in the light theme.
- Lighthouse scores, keyboard navigation and screen-reader behaviour.

The data is test data (repeated *H6 Oversell Test Event*, one-letter venues), so design with realistic
content in mind. Capturing created one more issued booking (2 tickets, *Promo Test Event*).
