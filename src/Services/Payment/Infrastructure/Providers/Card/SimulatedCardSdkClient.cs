using Microsoft.Extensions.Options;

namespace EventBooking.Payment.Infrastructure.Providers.Card;

/// <summary>
/// Stands in for a real card-network SDK (no live integration per CLAUDE.md "Technology baseline").
/// Shaped deliberately differently from the uniform IPaymentGateway contract so CardGatewayAdapter has
/// real translation work to do.
/// </summary>
public sealed record CardAuthorizationResult(bool Approved, string? AuthorizationCode, string? DeclineCode);

public sealed record CardReversalResult(bool Reversed, string? ReversalId, string? FailureCode);

public sealed class SimulatedCardSdkClient(IOptions<ProviderSimulationOptions> options)
{
    public CardAuthorizationResult Authorize(string cardToken, long amountMinorUnits, string currencyCode)
    {
        if (options.Value.Mode == ProviderSimulationMode.AlwaysFail)
        {
            return new CardAuthorizationResult(false, null, "card_declined");
        }

        return new CardAuthorizationResult(true, $"AUTH-{Guid.NewGuid():N}"[..20].ToUpperInvariant(), null);
    }

    public CardReversalResult Reverse(string authorizationCode, long amountMinorUnits)
    {
        if (options.Value.Mode == ProviderSimulationMode.AlwaysFail)
        {
            return new CardReversalResult(false, null, "card_reversal_failed");
        }

        return new CardReversalResult(true, $"REV-{Guid.NewGuid():N}"[..20].ToUpperInvariant(), null);
    }
}
