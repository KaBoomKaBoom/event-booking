using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.BankTransfer;

public sealed class BankTransferGatewayAdapter(SimulatedBankTransferSdkClient sdk) : IPaymentGateway
{
    public ProviderFamily Family => ProviderFamily.BankTransfer;

    public GatewayChargeResult Charge(GatewayChargeRequest request)
    {
        var result = sdk.InitiateTransfer(request.ProviderToken, request.Amount.Amount, request.Amount.Currency);
        return result.State == "SETTLED"
            ? new GatewayChargeResult(true, result.ReferenceNumber, null)
            : new GatewayChargeResult(false, null, "bank_transfer_rejected");
    }

    public GatewayRefundResult Refund(GatewayRefundRequest request)
    {
        var result = sdk.InitiateRefundTransfer(request.OriginalProviderReference, request.Amount.Amount, request.Amount.Currency);
        return result.State == "SETTLED"
            ? new GatewayRefundResult(true, result.ReferenceNumber, null)
            : new GatewayRefundResult(false, null, "bank_transfer_refund_rejected");
    }
}
