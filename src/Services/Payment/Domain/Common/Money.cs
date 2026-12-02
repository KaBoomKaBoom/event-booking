namespace EventBooking.Payment.Domain.Common;

/// <summary>decimal(18,2) amount plus an explicit ISO currency code (CLAUDE.md "Mandatory business invariants").</summary>
public readonly record struct Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
        {
            throw new DomainValidationException("Currency must be a 3-letter ISO 4217 code.");
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.ToEven);
        Currency = currency.ToUpperInvariant();
    }

    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        RequireSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        RequireSameCurrency(other);
        return new Money(Amount - other.Amount, Currency);
    }

    private void RequireSameCurrency(Money other)
    {
        if (other.Currency != Currency)
        {
            throw new DomainValidationException("Cannot combine amounts in different currencies.");
        }
    }
}
