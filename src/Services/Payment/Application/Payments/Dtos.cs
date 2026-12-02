namespace EventBooking.Payment.Application.Payments;

public sealed record QuoteLineInput(Guid TicketTypeId, int Quantity, decimal UnitPrice);

public sealed record BreakdownLineResult(string Label, decimal Amount);

public sealed record QuoteResult(
    Guid QuoteId, Guid BookingId, IReadOnlyList<BreakdownLineResult> Breakdown, decimal Total, string Currency, DateTimeOffset ExpiresAt);

public sealed record PaymentResult(
    Guid PaymentId, bool Success, string? ProviderReference, string? FailureReasonCode, decimal Amount, string Currency);

public sealed record RefundResult(Guid RefundId, bool Success, decimal Amount, string Currency, string? FailureReasonCode);
