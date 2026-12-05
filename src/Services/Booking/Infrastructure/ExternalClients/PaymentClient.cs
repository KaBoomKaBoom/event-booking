using System.Net.Http.Json;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.BuildingBlocks.Contracts;

namespace EventBooking.Booking.Infrastructure.ExternalClients;

/// <summary>Internal REST client to Payment's quote/pay/refund endpoints; registered through AddInternalRestClient (Polly + correlation + service credential).</summary>
public sealed class PaymentClient(HttpClient httpClient) : IPaymentClient
{
    private sealed record QuoteLineRequest(Guid TicketTypeId, int Quantity, decimal UnitPrice);
    private sealed record QuoteRequest(Guid BookingId, Guid UserId, Guid EventId, string Currency, List<QuoteLineRequest> Lines, string? PromoCode, bool IsEarlyBird);
    private sealed record BreakdownLineResponse(string Label, decimal Amount);
    private sealed record QuoteResponse(Guid QuoteId, Guid BookingId, List<BreakdownLineResponse> Breakdown, decimal Total, string Currency, DateTimeOffset ExpiresAt);

    private sealed record PayRequest(Guid BookingId, Guid UserId, Guid QuoteId, string ProviderFamily, string ProviderToken, string IdempotencyKey);
    private sealed record PayResponse(Guid PaymentId, bool Success, string? ProviderReference, string? FailureReasonCode, decimal Amount, string Currency);

    private sealed record RefundRequest(string Policy, string IdempotencyKey);
    private sealed record RefundResponse(Guid RefundId, bool Success, decimal Amount, string Currency, string? FailureReasonCode);

    private sealed record ValidatePromoCodeRequest(string Code, Guid EventId);
    private sealed record ValidatePromoCodeResponse(bool Valid);

    public async Task<PaymentQuoteResult> QuoteAsync(PaymentQuoteRequest request, CancellationToken cancellationToken)
    {
        var body = new QuoteRequest(
            request.BookingId, request.UserId, request.EventId, request.Currency,
            request.Lines.Select(l => new QuoteLineRequest(l.TicketTypeId, l.Quantity, l.UnitPrice)).ToList(),
            request.PromoCode, request.IsEarlyBird);

        using var response = await httpClient.PostAsJsonAsync("/api/internal/payments/quote", body, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<QuoteResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Payment quote response was empty.");

        return new PaymentQuoteResult(result.QuoteId, result.Total, result.Currency, result.ExpiresAt);
    }

    public async Task<PaymentChargeResult> ChargeAsync(PaymentChargeRequest request, CancellationToken cancellationToken)
    {
        var body = new PayRequest(request.BookingId, request.UserId, request.QuoteId, request.ProviderFamily, request.ProviderToken, request.IdempotencyKey);

        // Marks this call retry-safe for InternalRestClientExtensions' resilience handler: the server
        // treats repeated calls with the same idempotency key as one charge attempt.
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/api/internal/payments") { Content = JsonContent.Create(body) };
        httpRequest.Headers.Add(CorrelationHeaders.IdempotencyKey, request.IdempotencyKey);

        using var response = await httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<PayResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Payment charge response was empty.");

        return new PaymentChargeResult(result.PaymentId, result.Success, result.FailureReasonCode);
    }

    public async Task<PaymentRefundResult> RefundAsync(Guid paymentId, string policy, string idempotencyKey, CancellationToken cancellationToken)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/internal/payments/{paymentId}/refund")
        {
            Content = JsonContent.Create(new RefundRequest(policy, idempotencyKey)),
        };
        httpRequest.Headers.Add(CorrelationHeaders.IdempotencyKey, idempotencyKey);

        using var response = await httpClient.SendAsync(httpRequest, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<RefundResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Payment refund response was empty.");

        return new PaymentRefundResult(result.RefundId, result.Success, result.Amount, result.Currency);
    }

    public async Task<bool> ValidatePromoCodeAsync(string code, Guid eventId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync("/api/internal/payments/promo-codes/validate", new ValidatePromoCodeRequest(code, eventId), cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ValidatePromoCodeResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Promo code validation response was empty.");

        return result.Valid;
    }
}
