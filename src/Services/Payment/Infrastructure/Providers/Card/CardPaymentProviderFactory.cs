using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers.Card;

/// <summary>Abstract Factory concrete family: Card (17-design-patterns.md #5).</summary>
public sealed class CardPaymentProviderFactory(SimulatedCardSdkClient sdk) : IPaymentProviderFactory
{
    public ProviderFamily Family => ProviderFamily.Card;

    public IPaymentGateway CreateGateway() => new CardGatewayAdapter(sdk);

    public IPaymentValidator CreateValidator() => new CardPaymentValidator();

    public IReceiptFormatter CreateReceiptFormatter() => new CardReceiptFormatter();
}
