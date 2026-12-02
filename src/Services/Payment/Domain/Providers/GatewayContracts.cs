using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Providers;

public sealed record GatewayChargeRequest(string ProviderToken, Money Amount, string IdempotencyKey);

public sealed record GatewayChargeResult(bool Success, string? ProviderReference, string? FailureReasonCode);

public sealed record GatewayRefundRequest(string OriginalProviderReference, Money Amount, string IdempotencyKey);

public sealed record GatewayRefundResult(bool Success, string? ProviderReference, string? FailureReasonCode);

/// <summary>Adapter target interface: every provider family exposes this uniform shape (docs/implementation/17-design-patterns.md #6).</summary>
public interface IPaymentGateway
{
    ProviderFamily Family { get; }

    GatewayChargeResult Charge(GatewayChargeRequest request);

    GatewayRefundResult Refund(GatewayRefundRequest request);
}

/// <summary>Per-family input shape validation (e.g. simulated card-token format vs. simulated PayPal account format).</summary>
public interface IPaymentValidator
{
    bool IsValidToken(string providerToken);
}

public interface IReceiptFormatter
{
    string Format(Guid paymentId, Money amount, string providerReference, DateTimeOffset issuedAt);
}

/// <summary>
/// Abstract Factory: produces one family's compatible gateway/validator/formatter together
/// (docs/implementation/17-design-patterns.md #5).
/// </summary>
public interface IPaymentProviderFactory
{
    ProviderFamily Family { get; }

    IPaymentGateway CreateGateway();

    IPaymentValidator CreateValidator();

    IReceiptFormatter CreateReceiptFormatter();
}
