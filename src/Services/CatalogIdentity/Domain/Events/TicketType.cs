using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>A sellable category (e.g. Standard, VIP) with price, quantity and sales period (FR-07).</summary>
public sealed class TicketType : IPrototype<TicketType>
{
    public Guid Id { get; private init; }
    public Guid EventId { get; private set; }
    public string Name { get; private init; } = null!;
    public Money Price { get; private init; }
    public int Quantity { get; private init; }
    public DateTimeOffset SalesStart { get; private init; }
    public DateTimeOffset SalesEnd { get; private init; }

    private TicketType() { }

    internal static TicketType Create(
        Guid eventId, string name, Money price, int quantity, DateTimeOffset salesStart, DateTimeOffset salesEnd)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("Ticket type name is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainValidationException("Ticket type quantity must be positive.");
        }

        if (price.Amount <= 0)
        {
            throw new DomainValidationException("Ticket type price must be positive.");
        }

        if (salesEnd <= salesStart)
        {
            throw new DomainValidationException("Ticket type sales end must be after sales start.");
        }

        return new TicketType
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            Name = name.Trim(),
            Price = price,
            Quantity = quantity,
            SalesStart = salesStart,
            SalesEnd = salesEnd,
        };
    }

    /// <summary>Repository/cache reconstruction only: rebuilds a previously persisted ticket type with its stored identity.</summary>
    public static TicketType Rehydrate(Guid id, Guid eventId, string name, Money price, int quantity, DateTimeOffset salesStart, DateTimeOffset salesEnd) => new()
    {
        Id = id,
        EventId = eventId,
        Name = name,
        Price = price,
        Quantity = quantity,
        SalesStart = salesStart,
        SalesEnd = salesEnd,
    };

    /// <summary>Prototype: independent copy with a new identity, rebound to <paramref name="newEventId"/>.</summary>
    public TicketType Clone() => CloneForEvent(EventId);

    internal TicketType CloneForEvent(Guid newEventId) => new()
    {
        Id = Guid.NewGuid(),
        EventId = newEventId,
        Name = Name,
        Price = Price,
        Quantity = Quantity,
        SalesStart = SalesStart,
        SalesEnd = SalesEnd,
    };
}
