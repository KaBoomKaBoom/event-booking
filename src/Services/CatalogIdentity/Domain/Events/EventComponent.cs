using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>
/// Composite pattern component: a single event and a festival expose the same read/cancel surface so
/// callers can treat either uniformly (FR-10, docs/implementation/17-design-patterns.md #4).
/// </summary>
public abstract class EventComponent
{
    public abstract Guid Id { get; }
    public abstract string Title { get; }
    public abstract EventStatus Status { get; }
    public abstract (DateTimeOffset Start, DateTimeOffset End) GetSchedule();
    public abstract (Money Min, Money Max)? GetPriceRange();
    public abstract int GetTicketTypeCount();
    public abstract void Cancel(string reason, DateTimeOffset now);
}
