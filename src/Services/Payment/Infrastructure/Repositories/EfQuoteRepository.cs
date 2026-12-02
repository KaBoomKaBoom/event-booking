using System.Text.Json;
using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Domain.Common;
using EventBooking.Payment.Domain.Pricing;
using EventBooking.Payment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Payment.Infrastructure.Repositories;

/// <summary>
/// Quote's Lines/Breakdown are immutable value-object lists, stored as JSON columns rather than EF
/// relational child tables (see PaymentDbContext); this repository owns the (de)serialization.
/// </summary>
public sealed class EfQuoteRepository(PaymentDbContext dbContext) : IQuoteRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record QuoteLineRow(Guid TicketTypeId, int Quantity, decimal UnitPrice, string Currency);

    private sealed record BreakdownLineRow(string Label, decimal Amount, string Currency);

    public async Task<Quote?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var quote = await dbContext.Quotes.FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quote is null)
        {
            return null;
        }

        var entry = dbContext.Entry(quote);
        var linesJson = (string)entry.Property("LinesJson").CurrentValue!;
        var breakdownJson = (string)entry.Property("BreakdownJson").CurrentValue!;

        var lineRows = JsonSerializer.Deserialize<List<QuoteLineRow>>(linesJson, JsonOptions) ?? [];
        var breakdownRows = JsonSerializer.Deserialize<List<BreakdownLineRow>>(breakdownJson, JsonOptions) ?? [];

        var lines = lineRows.Select(r => new QuoteLine(r.TicketTypeId, r.Quantity, new Money(r.UnitPrice, r.Currency))).ToList();
        var breakdown = breakdownRows.Select(r => new PriceBreakdownLine(r.Label, new Money(r.Amount, r.Currency))).ToList();

        return Quote.Rehydrate(
            quote.Id, quote.BookingId, quote.UserId, quote.EventId, quote.Currency, quote.PromoCodeId,
            lines, breakdown, quote.Total, quote.CreatedAt, quote.ExpiresAt);
    }

    public async Task AddAsync(Quote quote, CancellationToken cancellationToken = default)
    {
        var entry = await dbContext.Quotes.AddAsync(quote, cancellationToken);

        var lineRows = quote.Lines.Select(l => new QuoteLineRow(l.TicketTypeId, l.Quantity, l.UnitPrice.Amount, l.UnitPrice.Currency));
        var breakdownRows = quote.Breakdown.Select(b => new BreakdownLineRow(b.Label, b.Amount.Amount, b.Amount.Currency));

        entry.Property("LinesJson").CurrentValue = JsonSerializer.Serialize(lineRows, JsonOptions);
        entry.Property("BreakdownJson").CurrentValue = JsonSerializer.Serialize(breakdownRows, JsonOptions);
    }
}
