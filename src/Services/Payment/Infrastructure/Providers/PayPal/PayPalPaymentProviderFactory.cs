using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.PayPal;

public sealed class PayPalPaymentProviderFactory(SimulatedPayPalSdkClient sdk) : IPaymentProviderFactory
{
    public ProviderFamily Family => ProviderFamily.PayPal;

    public IPaymentGateway CreateGateway() => new PayPalGatewayAdapter(sdk);

    public IPaymentValidator CreateValidator() => new PayPalPaymentValidator();

    public IReceiptFormatter CreateReceiptFormatter() => new PayPalReceiptFormatter();
}
