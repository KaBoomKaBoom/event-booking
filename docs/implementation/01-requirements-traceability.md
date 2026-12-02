# Requirements Traceability

Status means documented implementation contract; execution remains for the implementation phase. All priorities and targets below are copied from the source architecture. Automated testing and measurement tooling are out of scope for the current project; references to tests, k6, scans, coverage, or CI are deferred source verification and must not be implemented or claimed as completed.

## Functional requirements

| ID | Priority | Owning component | Implementation and acceptance evidence |
|---|---|---|---|
| FR-01 | Must | Catalog | Unique normalized email, strength validation, salted slow hash; registration integration test. |
| FR-02 | Must | Catalog/Gateway | Login establishes a 15-minute secure session cookie and seven-day secure refresh cookie; cookie lifecycle is documented. |
| FR-03 | Must | Gateway + all services | Attendee/Organizer/Administrator policies enforced through cookie authentication and service authorization. |
| FR-04 | Should | Catalog/Notification | Profile and channel preference endpoints; persistence and authorization tests. |
| FR-05 | Could | Catalog | Admin approval/deactivation and inactive-user rejection; role tests. |
| FR-06 | Must | Catalog | Organizer CRUD, publish/cancel, ownership checks; API tests. |
| FR-07 | Must | Catalog | Ticket type price/quantity/sales period validation; domain tests. |
| FR-08 | Should | Catalog/Booking | General admission or numbered-seat inventory; concurrency tests. |
| FR-09 | Should | Catalog | Deep clone resets identity/status/sales data; Prototype tests. |
| FR-10 | Should | Catalog/Booking | Festival composite, nested capacity/price/schedule and unit sale; Composite tests. |
| FR-11 | Must | Catalog | Published event list, title search, category/city/date filters, pagination; k6/API tests. |
| FR-12 | Must | Catalog | Details, ticket types, price and eventual availability; cache/API tests. |
| FR-13 | Must | Booking | Ten-minute default hold and expiry release; lifecycle integration test. |
| FR-14 | Must | Booking | Atomic quantity/seat reservation; 200 requests/50 inventory yields exactly 50 successes. |
| FR-15 | Must | Booking | Reserved/Paid/Issued/Used plus Expired/Cancelled/Refunded state machine; transition tests. |
| FR-16 | Must | Booking | Ordered validation chain: published, availability, active user, six-ticket limit, promo validity. |
| FR-17 | Should | Booking/Payment | Cancellation invokes configurable time-based refund policy; saga tests. |
| FR-18 | Should | Booking | Unique QR and one successful scan; duplicate scan conflict test. |
| FR-19 | Must | Booking | User-owned booking/ticket list/detail and status; authorization tests. |
| FR-20 | Must | Payment | Card, PayPal, bank-transfer abstractions; at least two simulated providers. |
| FR-21 | Must | Payment | Decorated base price with early bird, promo, VAT, fee and itemized breakdown. |
| FR-22 | Must | Payment | Percentage/fixed promo, dates, limit, optional event scope; concurrent-use test. |
| FR-23 | Must | Booking/Payment | Failure marks booking failed and releases inventory; p95 compensation under 5 seconds. |
| FR-24 | Must | Payment | Refund through original method; adapter/idempotency test. |
| FR-25 | Should | Payment | Provider-specific simulated receipt; receipt contract tests. |
| FR-26 | Must | Notification | Booking/payment/ticket/cancel/refund messages and 24-hour reminder. |
| FR-27 | Must | Notification | Email mandatory; SMS/push simulated optional per preference; failure isolation tests. |
| FR-28 | Must | Notification | Event/period sales and attendance projection; report integration tests. |
| FR-29 | Must | Notification | CSV and PDF exports; Template Method tests. |
| FR-30 | Could | Notification | Admin platform-wide statistics; role and aggregate tests. |
| FR-31 | Should | Frontend | Attendee, organizer, administrator SPA flows; five-step booking and responsive/accessibility checks. |

## Non-functional requirements

| ID | Target and verification | Owner / implementation evidence |
|---|---|---|
| NFR-01 | Catalog list/detail p95 <=300 ms, 200 users, warm cache, 5 min k6 | Catalog/Redis; k6. |
| NFR-02 | Filter/search p95 <=500 ms on 10,000 events | Catalog indexes; k6. |
| NFR-03 | Reservation p95 <=800 ms at 20 req/s including Catalog/Payment REST calls, excluding simulated provider | Booking transaction and REST clients; k6. |
| NFR-04 | Redis hit >=80%; cached median >=3x faster | Catalog cache metrics/k6. |
| NFR-05 | 2+ catalog instances; throughput >=1.6x | Compose scale comparison. |
| NFR-06 | 500 concurrent users, errors <1% | k6. |
| NFR-07 | 200 parallel requests/50 units: exactly 50, no oversell/seats | concurrency integration test. |
| NFR-08 | Test TTL 1 min, release <=30s after TTL | expiry worker integration test. |
| NFR-09 | Failed payment releases tickets within 2s and notifies p95 <=5s | failing-provider E2E. |
| NFR-10 | One payment charge per idempotency key; notification replay ten times gives one effect; no loss during 5 min outage | REST idempotency and broker stop/start tests. |
| NFR-11 | Notification down does not block 100% bookings; queue drains <=60s | chaos test. |
| NFR-12 | Killed container healthy <=30s | Docker recovery test. |
| NFR-13 | Every REST call timeout 1s, 2 idempotent retries, breaker after 5, clear failure <=5s and open-circuit failure <=200ms | Polly integration test. |
| NFR-14 | Protected endpoints 401/403 correctly; session cookie 15m, refresh cookie 7d | Manual/API verification deferred because automated testing is out of scope. |
| NFR-15 | PBKDF2/BCrypt >=100,000 equivalent; zero repository secrets | Implementation/configuration review; automated secret scanning is out of scope. |
| NFR-16 | Gateway 100 req/min/IP returns 429; lockout 5 failures/15m | abuse tests. |
| NFR-17 | Server validation, no string SQL, zero high ZAP findings | Implementation review; automated ZAP/validation tests are out of scope. |
| NFR-18 | Source target retained, but automated test coverage and pattern test classes are out of scope for this project phase | Deferred; not implemented or claimed. |
| NFR-19 | Source target retained, but automated unit-test execution is out of scope for this project phase | Deferred; not implemented or claimed. |
| NFR-20 | Complexity <=10, zero warnings, architecture rules pass | analyzers/NetArchTest. |
| NFR-21 | New provider/channel <=3 classes + 1 DI registration, no core edits | extension demonstration. |
| NFR-22 | Clean Compose healthy <=3m; service image <300MB | timed deployment/image inspection. |
| NFR-23 | Correlation on every request/event and every booking log; /health,/ready | log and endpoint checks. |
| NFR-24 | `decimal(18,2)` + currency; migrations create schema with zero manual steps | fresh DB test. |
| NFR-25 | Booking <=5 steps, Lighthouse performance >=80/accessibility >=85, 360px | Lighthouse/manual test. |

## Traceability status

Every source identifier FR-01..FR-31 and NFR-01..NFR-25 is represented above. Testing requirements are explicitly deferred in [testing and quality](12-testing-and-quality.md); unresolved measurement definitions are in [open questions](16-open-questions-and-assumptions.md).
