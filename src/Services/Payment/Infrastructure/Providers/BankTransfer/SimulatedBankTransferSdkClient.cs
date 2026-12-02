using Microsoft.Extensions.Options;

namespace EventBooking.Payment.Infrastructure.Providers.BankTransfer;

public sealed record BankTransferResult(string State, string? ReferenceNumber);

/// <summary>Stands in for a real SEPA/ACH transfer SDK; "SETTLED"/"REJECTED" states mimic typical batch-transfer vocabulary.</summary>
public sealed class SimulatedBankTransferSdkClient(IOptions<ProviderSimulationOptions> options)
{
    public BankTransferResult InitiateTransfer(string ibanToken, decimal amount, string currency) =>
        options.Value.Mode == ProviderSimulationMode.AlwaysFail
            ? new BankTransferResult("REJECTED", null)
            : new BankTransferResult("SETTLED", $"BT-{Guid.NewGuid():N}"[..22].ToUpperInvariant());

    public BankTransferResult InitiateRefundTransfer(string originalReference, decimal amount, string currency) =>
        options.Value.Mode == ProviderSimulationMode.AlwaysFail
            ? new BankTransferResult("REJECTED", null)
            : new BankTransferResult("SETTLED", $"BT-REF-{Guid.NewGuid():N}"[..22].ToUpperInvariant());
}
