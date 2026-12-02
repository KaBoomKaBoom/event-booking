using EventBooking.Payment.Domain.Providers;

namespace EventBooking.Payment.Application.Abstractions;

/// <summary>Looks up the Abstract Factory registered for a provider family.</summary>
public interface IPaymentProviderFactoryResolver
{
    IPaymentProviderFactory Resolve(ProviderFamily family);
}
