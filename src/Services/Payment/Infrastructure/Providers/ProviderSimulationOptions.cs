namespace EventBooking.Payment.Infrastructure.Providers;

public enum ProviderSimulationMode
{
    AlwaysSucceed,
    AlwaysFail,
}

public sealed class ProviderSimulationOptions
{
    public const string SectionName = "ProviderSimulation";

    public ProviderSimulationMode Mode { get; set; } = ProviderSimulationMode.AlwaysSucceed;
}
