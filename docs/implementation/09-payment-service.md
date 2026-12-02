# Payment Service

## Boundary and contracts

Payment owns quotes, promo codes/usages, payment attempts, refunds, receipts and provider adapters. It never owns bookings or inventory and never stores real card data. Booking calls the internal REST endpoints `POST /api/internal/payments/quote`, `POST /api/internal/payments` and `POST /api/internal/payments/{id}/refund`; clients may `GET /api/payments/{id}` and `GET /api/payment-methods`. Organizers use `POST/GET /api/promo-codes` within their event ownership scope. Payment does not use RabbitMQ.

Proposed quote request: `{bookingId, userId, eventId, lines:[{ticketTypeId, quantity, unitPrice}], currency, promoCode, at}`. Response: `{quoteId, subtotal, discounts[], taxableAmount, vat, serviceFee, total, currency, expiresAt}`. Quote timeout is governed by Booking's Polly policy. All commands carry idempotency keys.

## Pricing decisions (proposed pending confirmation)

Validate one currency per quote. Apply early-bird discount, then promo discount, then compute VAT on the discounted taxable subtotal, then add service fee; round each monetary line to two decimals using decimal arithmetic and a documented midpoint policy, with final total equal to the sum of displayed lines. Fixed discounts cannot make a line/subtotal negative. VAT/service rates come from configuration and the quote stores the applied rates. This order is explicitly a proposed default, not a source decision.

Promo codes have normalized unique code, percentage or fixed amount, start/end UTC, active flag, optional event ID, max uses and consumed uses/version. Reserve usage atomically with a unique `(promoCodeId, bookingId)` record and a conditional limit update; rollback/release usage on failed quote/payment according to the confirmed policy.

## Payment lifecycle

The internal payment REST command creates an idempotent Pending payment, selects a provider family, and executes the simulated provider adapter. Success returns provider reference/receipt; failure returns a safe reason/retryability. Refund REST uses the original provider/method and is idempotent. Booking owns the saga response handling and writes any notification message. Never log or accept PAN/CVV; simulated card input is a token/test value only.

## Provider patterns

- **Abstract Factory:** `IPaymentProviderFactory` creates processor, validator and receipt formatter; Card, PayPal and BankTransfer factories produce compatible families. At least two simulated factories are implemented.
- **Adapter:** `CardGatewayAdapter`, `PayPalGatewayAdapter`, and `BankTransferGatewayAdapter` implement `IPaymentGateway` around simulated SDK/client APIs and map provider errors to stable domain errors.
- **Strategy:** discount and refund policies (`PercentageDiscountStrategy`, `FixedAmountDiscountStrategy`, `BulkDiscountStrategy`; `FullRefundPolicy`, `PartialRefundPolicy`, `NoRefundPolicy`) are selected by configuration/data.
- **Decorator:** `BasePriceCalculator` is wrapped by early-bird, promo, service-fee and VAT decorators; each appends a `PriceBreakdown` line and preserves currency/rounding invariants.

## Data and reliability

`PromoCodes`, `PromoUsages`, `Payments`, `Refunds`, `Receipts`, and REST idempotency records are local EF entities. Money columns are `decimal(18,2)` with currency. Unique provider idempotency/reference keys prevent double charge/refund. Repeated payment/refund REST commands with the same idempotency key return the original result without a second provider operation.

## Verification

Test all price modifier combinations, rounding/currency, promo validity/scope/limits under concurrency, at least two providers, adapter error mapping, quote timeout, payment success/failure/refund, original-method refund, receipt output, idempotency and NFR-13/NFR-21 extension limits. No test uses live external payment services.
