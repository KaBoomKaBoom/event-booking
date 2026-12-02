# Open Questions and Assumptions

These are intentionally visible. The defaults are implementation proposals, not silently approved source requirements.

| Priority | Open question | Proposed default and consequence if unresolved |
|---|---|---|
| High | Exact ordering of synchronous REST calls and reservation transaction boundaries? | Booking validates through Catalog REST, reserves locally, obtains the Payment quote, then calls Payment pay with an idempotency key; confirm timeout/rollback behavior before coding. |
| High | Booking status versus payment status? | Separate state machines: booking Reserved/Paid/Issued/... and payment Pending/Completed/Failed/Refunded. Prevents payment retry from illegal booking transition. |
| High | When is a ticket issued? | On the idempotent successful Payment REST response in Booking, in the same transaction as Paid -> Issued and QR creation. |
| High | Seat/inventory schema? | One inventory row per numbered seat; quantity bucket for general admission; unique active seat constraint plus row locking/version. |
| High | Price modifier order, VAT, rounding and currency? | Early bird, promo, VAT, fee order documented in Payment; decimal two-place rounding per line and one currency. Confirmation affects totals/reports. |
| High | Promo usage reservation/rollback? | Claim atomically with quote/payment idempotency; release on failed payment, retain on completed payment. Confirm business policy. |
| High | Refund policy ownership/configuration? | Payment owns execution; Booking chooses policy based on event time and emits cancellation. Policy is configuration with full/partial/none strategies. |
| High | Cookie session storage, rotation/reuse detection? | Use hashed opaque session/refresh identifiers server-side; rotate the refresh cookie on every refresh and revoke the cookie family on reuse. Requires final cookie/CSRF agreement. |
| Medium | Availability REST cache TTL and failure behavior? | Booking is authoritative; Catalog calls Booking internal REST and caches availability for a few seconds, falling back to an unavailable/stale response rather than authorizing reservations. |
| Medium | Notification queue topology and retry/DLQ policy? | One durable RabbitMQ notification queue consumed only by Notification, with persistent messages, bounded retry and a durable dead-letter queue. Confirm names/retention. |
| Medium | Exact internal REST DTOs and notification message schemas? | Version OpenAPI REST contracts and notification envelope v1 with IDs/correlation and minimal display payloads; add compatibility fixtures. |
| Medium | Reminder scheduler/time zone/duplicate prevention? | UTC event time, claim row keyed by event/user/reminder type, enqueue at 24h; confirm local timezone/user preference behavior. |
| Medium | Revenue definition after refunds/cancellations? | Gross paid and net after refunds as separate fields; reports label both. |
| Medium | Projection freshness/recovery? | Expose `generatedAt`, replay source events into rebuilt projection, never resend notifications during replay. |
| Medium | Performance dataset and exact percentile method? | Source reference environment/dataset, 5-minute steady state for NFR-01, k6 thresholds and recorded run artifacts. |
| Low | Which PDF library and simulated provider details? | Use a compatible .NET PDF library/provider adapters only after dependency review; no real integrations. |
| Low | Festival inventory/sale semantics? | Booking expands festival ticket into child-event units under one booking; confirm capacity and cancellation semantics. |

## Risks

The highest risks are REST saga boundaries, inventory concurrency, notification message/schema drift, report freshness from multiple REST sources, and quantitative targets on student hardware. Resolve High items before implementing the affected phase. Keep all defaults in code/configuration behind tests so confirmed changes do not require cross-service persistence sharing.
