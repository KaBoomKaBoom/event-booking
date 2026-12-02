using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.PayPal;

public sealed class PayPalGatewayAdapter(SimulatedPayPalSdkClient sdk) : IPaymentGateway
{
    public ProviderFamily Family => ProviderFamily.PayPal;

    public GatewayChargeResult Charge(GatewayChargeRequest request)
    {
        var result = sdk.CreateOrder(request.ProviderToken, request.Amount.Amount, request.Amount.Currency);
        return result.Status == "COMPLETED"
            ? new GatewayChargeResult(true, result.OrderId, null)
            : new GatewayChargeResult(false, null, "paypal_declined");
    }

    public GatewayRefundResult Refund(GatewayRefundRequest request)
    {
        var result = sdk.RefundOrder(request.OriginalProviderReference, request.Amount.Amount);
        return result.Status == "COMPLETED"
            ? new GatewayRefundResult(true, result.RefundId, null)
            : new GatewayRefundResult(false, null, "paypal_refund_declined");
    }
}
