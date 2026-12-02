using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Infrastructure.Providers;

public sealed class PaymentProviderFactoryResolver(IEnumerable<IPaymentProviderFactory> factories) : IPaymentProviderFactoryResolver
{
    public IPaymentProviderFactory Resolve(ProviderFamily family) =>
        factories.FirstOrDefault(f => f.Family == family)
        ?? throw new ValidationFailedException($"No provider factory is registered for family '{family}'.");
}
