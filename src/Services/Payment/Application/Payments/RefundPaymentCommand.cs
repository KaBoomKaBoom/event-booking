namespace EventBooking.Payment.Application.Payments;

public sealed record RefundPaymentCommand(Guid PaymentId, string Policy, string IdempotencyKey);
