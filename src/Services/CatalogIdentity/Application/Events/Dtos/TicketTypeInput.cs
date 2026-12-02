namespace EventBooking.CatalogIdentity.Application.Events.Dtos;

public sealed record TicketTypeInput(
    string Name,
    decimal PriceAmount,
    string Currency,
    int Quantity,
    DateTimeOffset SalesStart,
    DateTimeOffset SalesEnd);
