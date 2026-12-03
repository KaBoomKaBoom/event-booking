# Payment Service

> **Status:** Phase 4 vertical slice implemented on branch `payment/phase4-quote-pay-providers`. Internal quote/pay/refund REST, three simulated provider families, and the Abstract Factory/Adapter/Strategy/Decorator patterns are real runtime behavior. The public `GET /api/payments/{id}` and organizer-scoped promo-code CRUD endpoints are deferred (see "Known gaps"). Update this document in the same change set as every further Payment implementation change.

## Authoritative specification

See [Payment implementation specification](../implementation/09-payment-service.md), [component documentation standard](../implementation/18-component-documentation-standard.md), [shared REST contracts](../implementation/04-shared-contracts-and-messaging.md), and [open questions](../implementation/16-open-questions-and-assumptions.md) ("Refund policy ownership/configuration", "Price modifier order, VAT, rounding and currency", "Promo usage reservation/rollback").

## Architecture and ownership

`Domain` (no references): `Money` value object (`decimal(18,2)` + currency); `Promotions/PromoCode` and `PromoUsage`; `Pricing/Quote`, `QuoteLine`, `PriceBreakdownLine`, the Decorator chain (`IPriceCalculator`, `BasePriceCalculator`, `EarlyBirdPriceDecorator`, `PromoPriceDecorator`, `VatPriceDecorator`, `ServiceFeePriceDecorator`), and the Strategy discount types (`IDiscountStrategy`, `PercentageDiscountStrategy`, `FixedAmountDiscountStrategy`, `BulkDiscountStrategy` — defined but not yet wired into the quote handler beyond `PromoCode`'s own discount calculation); `Payments/PaymentTransaction` (named to avoid colliding with the `EventBooking.Payment` root namespace), `Refund`, `Receipt`, the refund Strategy (`IRefundPolicy`, `FullRefundPolicy`, `PartialRefundPolicy`, `NoRefundPolicy`, `RefundPolicySelector`), and the Abstract-Factory/Adapter port interfaces (`IPaymentProviderFactory`, `IPaymentGateway`, `IPaymentValidator`, `IReceiptFormatter`) in `Providers/GatewayContracts.cs`.

`Application` (references `Domain`): ports in `Abstractions/` (`IClock`, `IUnitOfWork`, `IPricingConfiguration`, `IPaymentProviderFactoryResolver`, `IPromoCodeRepository`, `IPromoUsageRepository`, `IQuoteRepository`, `IPaymentRepository`, `IRefundRepository`, `IReceiptRepository`); command handlers in `Payments/` (`GetQuoteHandler`, `CreatePaymentHandler`, `RefundPaymentHandler`) plus their command/result DTOs.

`Infrastructure` (references `Domain`/`Application`/`BuildingBlocks.Contracts`/`BuildingBlocks.Observability`; packages `Microsoft.EntityFrameworkCore` 10.0.15, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.4): `Persistence/PaymentDbContext` (+ `PaymentDbContextFactory` for design-time migrations, `EfUnitOfWork`, `SystemClock`), `Repositories/Ef*Repository` implementations, `Pricing/PricingOptions`+`PricingConfiguration`, and `Providers/` with one subfolder per family — `Card/`, `PayPal/`, `BankTransfer/` — each holding a simulated SDK client, an `IPaymentGateway` Adapter, an `IPaymentValidator`, an `IReceiptFormatter`, and an `IPaymentProviderFactory` (Abstract Factory), plus `PaymentProviderFactoryResolver` and `ProviderSimulationOptions`.

`Api` (composition root; package `Microsoft.EntityFrameworkCore.Design` 10.0.15, `PrivateAssets=all`): `Contracts/PaymentContracts.cs` (HTTP DTOs, distinct from Application DTOs), `ExceptionHandling/PaymentExceptionMiddleware` (maps `ValidationFailedException`/`DomainValidationException` → 400, `ResourceNotFoundException` → 404, `ConflictException`/`InvalidStateTransitionException` → 409), `Controllers/InternalPaymentsController` and `Controllers/PaymentMethodsController`, `Program.cs` (DI registration, EF migration at startup).

Payment never registers a RabbitMQ client or consumer — consistent with the architecture rule that Payment does not use the notification queue. It never queries another service's database; it has no dependency on Catalog's or Booking's data beyond the IDs (`bookingId`, `userId`, `eventId`, `ticketTypeId`) Booking supplies in the quote/pay request bodies.

`appsettings.json`: `ConnectionStrings:PaymentDb`, `Pricing:VatRate`/`ServiceFeeRate`/`Currency`/`QuoteLifetimeMinutes`/`PartialRefundRetainedFraction`, `ServiceCredentials:Inbound`, `ProviderSimulation:Mode` (`AlwaysSucceed`|`AlwaysFail` — deterministic for manual verification; no live provider is ever called).

## Entity definitions

| Entity | Key fields | Notes |
|---|---|---|
| `PromoCode` | `Id`, `NormalizedCode` (unique), `DiscountType` (Percentage/FixedAmount), `PercentageValue`/`FixedAmountValue` (`Money?`), `EventId?`, `StartsAt`/`EndsAt`, `Active`, `MaxUses`, `ConsumedUses`, `Version` | `ReserveUsage(expectedVersion)` throws on concurrent exhaustion (optimistic check); `ReleaseUsage()` on failed payment. |
| `PromoUsage` | `Id`, `PromoCodeId`, `BookingId` (unique together), `Released`, `CreatedAt` | One claim row per booking; reserved at quote time, never re-reserved on a retried quote for the same booking. |
| `Quote` | `Id`, `BookingId`, `UserId`, `EventId`, `Currency`, `PromoCodeId?`, `Total` (`Money`), `CreatedAt`, `ExpiresAt`; `Lines`/`Breakdown` (in-memory lists, JSON-serialized — see "Data and persistence") | `IsExpired(now)`; immutable once created, reconstructed via `Rehydrate` for reads (never for new quotes, which always go through `Create`). |
| `PaymentTransaction` | `Id`, `BookingId`, `UserId`, `QuoteId`, `ProviderFamily`, `Amount` (`Money`), `IdempotencyKey` (unique), `Status` (Pending/Succeeded/Failed), `ProviderReference?`, `FailureReasonCode?`, `CreatedAt`, `CompletedAt?` | `MarkSucceeded`/`MarkFailed` only from `Pending`; repeated idempotency key returns the stored result without a second provider call. |
| `Refund` | `Id`, `PaymentId`, `Policy` (Full/Partial/None), `Amount`, `IdempotencyKey` (unique), `Status`, `ProviderReference?`, `FailureReasonCode?` | Policy is chosen by the caller (Booking), not computed here; Payment only executes that policy's Strategy amount calculation. |
| `Receipt` | `Id`, `PaymentId`, `ReceiptNumber` (unique), `Amount`, `FormattedLines`, `IssuedAt` | `FormattedLines` is the Abstract-Factory-selected `IReceiptFormatter` output, stored verbatim. |

## Data and persistence

`Quote.Lines`/`Quote.Breakdown` are immutable value-object lists with no independent identity or query need, so they are **not** EF relational child tables: `PaymentDbContext` ignores both properties and maps two `jsonb`-shaped string shadow properties (`LinesJson`, `BreakdownJson`) instead. `EfQuoteRepository` owns the `System.Text.Json` (de)serialization and reconstructs a `Quote` via `Quote.Rehydrate` on read — the same "ignore the in-memory collection, reassemble explicitly" approach used for Catalog's `Festival.Items`. All `Money` value objects map through EF Core `ComplexProperty` (two columns: amount `decimal(18,2)`, 3-char currency). Migration `20261202165156_InitialCreate` creates `promo_codes`, `promo_usages`, `quotes`, `payments`, `refunds`, `receipts` with unique indexes on `promo_codes.NormalizedCode`, `payments.IdempotencyKey`, `refunds.IdempotencyKey`, `receipts.ReceiptNumber`, and `(PromoCodeId, BookingId)` on `promo_usages`.

## API endpoint reference

| Method/path | Auth | Success | Error cases |
|---|---|---|---|
| `POST /api/internal/payments/quote` | internal service credential | `200` `QuoteResponse{quoteId, bookingId, breakdown[], total, currency, expiresAt}` | `400` invalid/expired/inapplicable promo code or empty line list |
| `POST /api/internal/payments` | internal service credential | `200` `PaymentResponse{paymentId, success, providerReference?, failureReasonCode?, amount, currency}` (idempotent — repeat calls with the same key return the original result) | `400` unknown provider family or invalid simulated token; `404` quote not found; `409` quote expired |
| `POST /api/internal/payments/{id}/refund` | internal service credential | `200` `RefundResponse{refundId, success, amount, currency, failureReasonCode?}` (idempotent) | `400` unknown policy; `404` payment not found; `409` payment not in Succeeded status |
| `GET /api/payment-methods` | anonymous | `200` `[{family, displayName}]` for Card/PayPal/BankTransfer | — |
| `GET /health` | anonymous | liveness only | — |
| `GET /ready` | anonymous | readiness: `postgres` (`PaymentDbContext.Database.CanConnectAsync`). `200` only if it succeeds; `503` otherwise. Payment has no Redis or RabbitMQ dependency, so no corresponding checks exist. | — |

`/api/internal/*` is reachable only behind `UseServiceCredentialValidation()` (shared secret header) and is never routed by the gateway, per `06-api-gateway-specification.md`.

## Important services and collaborators

- **Decorator chain** (`GetQuoteHandler`): `ServiceFeePriceDecorator(VatPriceDecorator(PromoPriceDecorator(EarlyBirdPriceDecorator(BasePriceCalculator))))`, matching the proposed order in `09-payment-service.md` ("early-bird, then promo, then VAT on the discounted taxable subtotal, then service fee" — explicitly a proposed default, not a confirmed source decision).
- **Abstract Factory + Adapter** (`CreatePaymentHandler`/`RefundPaymentHandler`): `PaymentProviderFactoryResolver` picks the family's `IPaymentProviderFactory`; each factory's `CreateGateway()` returns an `IPaymentGateway` Adapter (`CardGatewayAdapter`, `PayPalGatewayAdapter`, `BankTransferGatewayAdapter`) wrapping a differently-shaped simulated SDK client (`SimulatedCardSdkClient.Authorize/Reverse`, `SimulatedPayPalSdkClient.CreateOrder/RefundOrder`, `SimulatedBankTransferSdkClient.InitiateTransfer/InitiateRefundTransfer`) and mapping each SDK's own result shape to the uniform `GatewayChargeResult`/`GatewayRefundResult` with stable reason codes (`card_declined`, `paypal_declined`, `bank_transfer_rejected`, …).
- **Strategy** (`RefundPaymentHandler`): `RefundPolicySelector.Resolve(kind, partialRetainedFraction)` picks `FullRefundPolicy`/`PartialRefundPolicy`/`NoRefundPolicy` from the policy kind the caller supplies; `PromoCode.CalculateDiscount` and the `IDiscountStrategy` family are the discount-side Strategy participants.
- **Idempotency**: `IPaymentRepository.GetByIdempotencyKeyAsync`/`IRefundRepository.GetByIdempotencyKeyAsync` short-circuit before any provider call, satisfying "repeated payment/refund REST commands with the same idempotency key return the original result without a second provider operation."

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:PaymentDb` | Npgsql connection string (own private database; no other service may read it). |
| `Pricing:VatRate`, `Pricing:ServiceFeeRate` | Decorator rates; `0.0` placeholders pending confirmed business rates. |
| `Pricing:QuoteLifetimeMinutes` | Quote expiry window (default 15; not yet reconciled against Booking's 10-minute reservation hold — see "Known gaps"). |
| `Pricing:PartialRefundRetainedFraction` | Fraction retained (not refunded) under `PartialRefundPolicy`. |
| `ServiceCredentials:Inbound` | Shared secret validated on every `/api/internal/*` request. |
| `ProviderSimulation:Mode` | `AlwaysSucceed`/`AlwaysFail` — deterministic outcome for manual verification; never a live provider. |

## Requirement coverage

Implements the Payment-owned portion of FR saga steps 4–6 and 9 (quote, pay, refund) from `08-booking-service.md`'s saga description, and the "Payment lifecycle"/"Provider patterns"/"Data and reliability" sections of `09-payment-service.md`. Required design patterns (Abstract Factory, Adapter, Strategy, Decorator) are implemented as real runtime behavior per `17-design-patterns.md`, manually traceable through `CreatePaymentHandler`/`RefundPaymentHandler`/`GetQuoteHandler`.

## Known gaps (explicitly deferred, not silently resolved)

- **No caller identity yet.** Booking (the only intended caller of the internal endpoints) does not exist yet, so the quote/pay/refund flow has not been exercised end-to-end against a real saga — only verified by `dotnet build` and manual code reading. `GET /api/payments/{id}` (owner/admin-scoped) and the organizer-scoped `POST/GET /api/promo-codes` endpoints are deferred: both need the cross-service identity-forwarding mechanism (gateway validates the session cookie against Catalog, then forwards trusted user context — `06-api-gateway-specification.md`) that does not exist yet and will be added when Booking's phase 4 slice needs it.
- **Promo code authoring has no endpoint.** `PromoCode`/`PromoUsage` domain and repository support exist and are exercised by `GetQuoteHandler`, but there is no way to create a promo code except directly in the database; the organizer-facing CRUD endpoint is deferred with the identity-forwarding gap above.
- **Bulk discount strategy is defined but unused.** `BulkDiscountStrategy` exists in `Domain/Pricing/DiscountStrategy.cs` but `GetQuoteHandler` does not yet select discount strategies by quantity threshold — only `PromoCode.CalculateDiscount` and the early-bird decorator are wired. Revisit once the pricing-order open question is confirmed.
- **Quote lifetime vs. reservation hold** are two independently configured TTLs (`Pricing:QuoteLifetimeMinutes` here vs. Booking's 10-minute hold) that have not been reconciled; `16-open-questions-and-assumptions.md`'s "Exact ordering of synchronous REST calls and reservation transaction boundaries" remains open.
- **Deferred verification**: automated testing remains out of scope per `12-testing-and-quality.md`. No live broker/database was exercised; verification is `dotnet build` (clean, 0 warnings) plus `dotnet ef migrations add` succeeding plus manual code reading against the design-pattern and saga-step requirements above.

## Runtime status and update log

- 2026-12-03 — Phase 10 (H6) migrations/policy review: confirmed by code read that `Program.cs` calls `dbContext.Database.Migrate()` at startup before `app.Run()`, the same pattern as Catalog, Booking, and Notification & Reporting — zero manual schema steps required anywhere. Also exercised live as the stopped dependency in Booking's circuit-breaker failure-injection test (see `docs/components/booking-service.md`'s 2026-12-03 entry): a fixed predicate bug in the shared `InternalRestClientExtensions` meant the breaker had never actually opened against a hung/unreachable Payment before this pass.
- 2026-12-02 — Skeleton created (roadmap phase 2).
- 2026-12-02 — Phase 3: wired the shared service-credential validation middleware ahead of any internal endpoint existing.
- 2026-12-02 — Phase 4: implemented the full quote/pay/refund vertical slice, EF Core persistence with migration `InitialCreate`, three simulated provider families, and the Abstract Factory/Adapter/Strategy/Decorator patterns. See "Known gaps" for what remains deferred pending Booking's existence and the cross-service identity-forwarding mechanism.
