using EventBooking.Payment.Domain.Common;

namespace EventBooking.Payment.Domain.Pricing;

public sealed record QuoteLine(Guid TicketTypeId, int Quantity, Money UnitPrice)
{
    public Money LineTotal => new(UnitPrice.Amount * Quantity, UnitPrice.Currency);
}

/// <summary>One step's contribution to the price, in the order it was applied (Decorator pattern output).</summary>
public sealed record PriceBreakdownLine(string Label, Money Amount);
