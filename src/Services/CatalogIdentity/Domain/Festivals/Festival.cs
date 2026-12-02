using EventBooking.CatalogIdentity.Domain.Common;
using EventBooking.CatalogIdentity.Domain.Events;

namespace EventBooking.CatalogIdentity.Domain.Festivals;

/// <summary>
/// Composite pattern composite: a named grouping of events whose schedule, price range and cancellation
/// aggregate across its children (FR-10, docs/implementation/17-design-patterns.md #4).
/// </summary>
public sealed class Festival : EventComponent
{
    private readonly List<EventComponent> _items = [];
    private Guid _id;
    private string _title = null!;

    public override Guid Id => _id;
    public Guid OwnerId { get; private init; }
    public override string Title => _title;
    public DateTimeOffset CreatedAt { get; private init; }

    public IReadOnlyCollection<EventComponent> Items => _items;

    private Festival() { }

    public static Festival Create(Guid ownerId, string title, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainValidationException("Festival title is required.");
        }

        return new Festival
        {
            _id = Guid.NewGuid(),
            OwnerId = ownerId,
            _title = title.Trim(),
            CreatedAt = now,
        };
    }

    /// <summary>Repository reconstruction only: rebuilds a previously persisted festival from its stored identity and already-loaded children.</summary>
    public static Festival FromPersisted(Guid id, Guid ownerId, string title, DateTimeOffset createdAt, IEnumerable<EventComponent> items)
    {
        var festival = new Festival
        {
            _id = id,
            OwnerId = ownerId,
            _title = title,
            CreatedAt = createdAt,
        };

        festival._items.AddRange(items);
        return festival;
    }

    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    /// <summary>Attaches an already-loaded component (FR-10: an event owned by the same organizer).</summary>
    public void AddItem(EventComponent item)
    {
        if (_items.Any(existing => existing.Id == item.Id))
        {
            throw new DomainValidationException("This event is already part of the festival.");
        }

        _items.Add(item);
    }

    public void RemoveItem(Guid eventComponentId)
    {
        var removed = _items.RemoveAll(item => item.Id == eventComponentId);
        if (removed == 0)
        {
            throw new DomainValidationException("That event is not part of the festival.");
        }
    }

    public override EventStatus Status =>
        _items.Count == 0 ? EventStatus.Draft
        : _items.All(i => i.Status == EventStatus.Cancelled) ? EventStatus.Cancelled
        : _items.Any(i => i.Status == EventStatus.Published) ? EventStatus.Published
        : EventStatus.Draft;

    public override (DateTimeOffset Start, DateTimeOffset End) GetSchedule()
    {
        if (_items.Count == 0)
        {
            return (CreatedAt, CreatedAt);
        }

        var schedules = _items.Select(i => i.GetSchedule()).ToList();
        return (schedules.Min(s => s.Start), schedules.Max(s => s.End));
    }

    public override (Money Min, Money Max)? GetPriceRange()
    {
        var ranges = _items.Select(i => i.GetPriceRange()).Where(r => r is not null).Select(r => r!.Value).ToList();
        if (ranges.Count == 0)
        {
            return null;
        }

        var currency = ranges[0].Min.Currency;
        var min = ranges.Min(r => r.Min.Amount);
        var max = ranges.Max(r => r.Max.Amount);
        return (new Money(min, currency), new Money(max, currency));
    }

    public override int GetTicketTypeCount() => _items.Sum(i => i.GetTicketTypeCount());

    /// <summary>Cancelling a festival cancels every child event too (propagation through the composite).</summary>
    public override void Cancel(string reason, DateTimeOffset now)
    {
        foreach (var item in _items.Where(i => i.Status != EventStatus.Cancelled))
        {
            item.Cancel(reason, now);
        }
    }
}
