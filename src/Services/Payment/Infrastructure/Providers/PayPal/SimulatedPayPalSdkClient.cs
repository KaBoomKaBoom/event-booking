using Microsoft.Extensions.Options;

namespace EventBooking.Payment.Infrastructure.Providers.PayPal;

public sealed record PayPalOrderResult(string Status, string? OrderId);

public sealed record PayPalRefundResult(string Status, string? RefundId);

/// <summary>Stands in for a real PayPal SDK; status strings mimic PayPal's own "COMPLETED"/"DECLINED" vocabulary.</summary>
public sealed class SimulatedPayPalSdkClient(IOptions<ProviderSimulationOptions> options)
{
    public PayPalOrderResult CreateOrder(string payerAccountToken, decimal amount, string currency) =>
        options.Value.Mode == ProviderSimulationMode.AlwaysFail
            ? new PayPalOrderResult("DECLINED", null)
            : new PayPalOrderResult("COMPLETED", $"PP-ORDER-{Guid.NewGuid():N}"[..24].ToUpperInvariant());

    public PayPalRefundResult RefundOrder(string orderId, decimal amount) =>
        options.Value.Mode == ProviderSimulationMode.AlwaysFail
            ? new PayPalRefundResult("DECLINED", null)
            : new PayPalRefundResult("COMPLETED", $"PP-REFUND-{Guid.NewGuid():N}"[..24].ToUpperInvariant());
}
