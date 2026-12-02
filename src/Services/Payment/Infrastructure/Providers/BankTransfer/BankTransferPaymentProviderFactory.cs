using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.BankTransfer;

public sealed class BankTransferPaymentProviderFactory(SimulatedBankTransferSdkClient sdk) : IPaymentProviderFactory
{
    public ProviderFamily Family => ProviderFamily.BankTransfer;

    public IPaymentGateway CreateGateway() => new BankTransferGatewayAdapter(sdk);

    public IPaymentValidator CreateValidator() => new BankTransferPaymentValidator();

    public IReceiptFormatter CreateReceiptFormatter() => new BankTransferReceiptFormatter();
}
