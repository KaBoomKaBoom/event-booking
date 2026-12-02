namespace EventBooking.CatalogIdentity.Domain.Common;

/// <summary>decimal(18,2) amount plus an explicit ISO currency code (CLAUDE.md "Mandatory business invariants").</summary>
public readonly record struct Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0)
        {
            throw new DomainValidationException("Money amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
        {
            throw new DomainValidationException("Currency must be a 3-letter ISO 4217 code.");
        }

        Amount = decimal.Round(amount, 2, MidpointRounding.ToEven);
        Currency = currency.ToUpperInvariant();
    }
}
