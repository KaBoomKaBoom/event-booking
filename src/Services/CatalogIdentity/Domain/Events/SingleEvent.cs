using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>Composite "leaf": adapts a plain <see cref="Event"/> to the <see cref="EventComponent"/> surface.</summary>
public sealed class SingleEvent : EventComponent
{
    public Event Event { get; }

    public SingleEvent(Event @event)
    {
        Event = @event ?? throw new ArgumentNullException(nameof(@event));
    }

    public override Guid Id => Event.Id;
    public override string Title => Event.Title;
    public override EventStatus Status => Event.Status;

    public override (DateTimeOffset Start, DateTimeOffset End) GetSchedule() => (Event.StartsAt, Event.EndsAt);

    public override (Money Min, Money Max)? GetPriceRange()
    {
        if (Event.TicketTypes.Count == 0)
        {
            return null;
        }

        var currency = Event.TicketTypes.First().Price.Currency;
        var min = Event.TicketTypes.Min(t => t.Price.Amount);
        var max = Event.TicketTypes.Max(t => t.Price.Amount);
        return (new Money(min, currency), new Money(max, currency));
    }

    public override int GetTicketTypeCount() => Event.TicketTypes.Count;

    public override void Cancel(string reason, DateTimeOffset now) => Event.Cancel(reason, now);
}
