using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.Card;

/// <summary>Adapter: translates the simulated card SDK's shape into the uniform IPaymentGateway contract (17-design-patterns.md #6).</summary>
public sealed class CardGatewayAdapter(SimulatedCardSdkClient sdk) : IPaymentGateway
{
    public ProviderFamily Family => ProviderFamily.Card;

    public GatewayChargeResult Charge(GatewayChargeRequest request)
    {
        var minorUnits = (long)(request.Amount.Amount * 100);
        var result = sdk.Authorize(request.ProviderToken, minorUnits, request.Amount.Currency);
        return result.Approved
            ? new GatewayChargeResult(true, result.AuthorizationCode, null)
            : new GatewayChargeResult(false, null, result.DeclineCode ?? "card_declined");
    }

    public GatewayRefundResult Refund(GatewayRefundRequest request)
    {
        var minorUnits = (long)(request.Amount.Amount * 100);
        var result = sdk.Reverse(request.OriginalProviderReference, minorUnits);
        return result.Reversed
            ? new GatewayRefundResult(true, result.ReversalId, null)
            : new GatewayRefundResult(false, null, result.FailureCode ?? "card_reversal_failed");
    }
}
