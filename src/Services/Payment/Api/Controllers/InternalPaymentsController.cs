using EventBooking.Payment.Api.Contracts;
using EventBooking.Payment.Application.Payments;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Payment.Api.Controllers;

/// <summary>
/// Protected internal REST endpoints Booking's saga calls (CLAUDE.md "Communication and consistency
/// rules"): quote, pay, refund. Reached only behind the service-credential check the gateway never
/// routes (06-api-gateway-specification.md).
/// </summary>
[ApiController]
[Route("api/internal/payments")]
public sealed class InternalPaymentsController(
    GetQuoteHandler quoteHandler, CreatePaymentHandler paymentHandler, RefundPaymentHandler refundHandler,
    ValidatePromoCodeHandler validatePromoCodeHandler) : ControllerBase
{
    [HttpPost("promo-codes/validate")]
    public async Task<ActionResult<ValidatePromoCodeResponse>> ValidatePromoCodeAsync([FromBody] ValidatePromoCodeRequest request, CancellationToken cancellationToken)
    {
        var valid = await validatePromoCodeHandler.HandleAsync(new ValidatePromoCodeCommand(request.Code, request.EventId), cancellationToken);
        return Ok(new ValidatePromoCodeResponse(valid));
    }

    [HttpPost("quote")]
    public async Task<ActionResult<QuoteResponse>> QuoteAsync([FromBody] QuoteRequest request, CancellationToken cancellationToken)
    {
        var result = await quoteHandler.HandleAsync(
            new GetQuoteCommand(
                request.BookingId, request.UserId, request.EventId, request.Currency,
                request.Lines.Select(l => new QuoteLineInput(l.TicketTypeId, l.Quantity, l.UnitPrice)).ToList(),
                request.PromoCode, request.IsEarlyBird, DateTimeOffset.UtcNow),
            cancellationToken);

        return Ok(new QuoteResponse(
            result.QuoteId, result.BookingId,
            result.Breakdown.Select(b => new BreakdownLineResponse(b.Label, b.Amount)).ToList(),
            result.Total, result.Currency, result.ExpiresAt));
    }

    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> PayAsync([FromBody] CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await paymentHandler.HandleAsync(
            new CreatePaymentCommand(request.BookingId, request.UserId, request.QuoteId, request.ProviderFamily, request.ProviderToken, request.IdempotencyKey),
            cancellationToken);

        return Ok(new PaymentResponse(result.PaymentId, result.Success, result.ProviderReference, result.FailureReasonCode, result.Amount, result.Currency));
    }

    [HttpPost("{id:guid}/refund")]
    public async Task<ActionResult<RefundResponse>> RefundAsync(Guid id, [FromBody] RefundRequest request, CancellationToken cancellationToken)
    {
        var result = await refundHandler.HandleAsync(new RefundPaymentCommand(id, request.Policy, request.IdempotencyKey), cancellationToken);

        return Ok(new RefundResponse(result.RefundId, result.Success, result.Amount, result.Currency, result.FailureReasonCode));
    }
}
