using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>
/// Organizer-owned event (FR-06, FR-07). Only <see cref="EventBuilder"/> can construct a valid instance;
/// there is no public multi-argument constructor (Builder pattern, docs/implementation/17-design-patterns.md #1).
/// </summary>
public sealed class Event : IPrototype<Event>
{
    private readonly List<TicketType> _ticketTypes = [];

    public Guid Id { get; private init; }
    public Guid OwnerId { get; private init; }
    public EventStatus Status { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public string Venue { get; private set; } = null!;
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public string Category { get; private set; } = null!;
    public string City { get; private set; } = null!;
    public AdmissionMode AdmissionMode { get; private init; }
    public int Version { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }
    public string? CancelledReason { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    public IReadOnlyCollection<TicketType> TicketTypes => _ticketTypes;

    private Event() { }

    /// <summary>Called only by <see cref="EventBuilder"/> after every invariant has been checked.</summary>
    internal static Event CreateDraft(
        Guid ownerId,
        string title,
        string description,
        string venue,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string category,
        string city,
        AdmissionMode admissionMode,
        IReadOnlyCollection<(string Name, Money Price, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd)> ticketTypes,
        DateTimeOffset now)
    {
        var @event = new Event
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Status = EventStatus.Draft,
            Title = title,
            Description = description,
            Venue = venue,
            StartsAt = startsAt,
            EndsAt = endsAt,
            Category = category,
            City = city,
            AdmissionMode = admissionMode,
            Version = 0,
            CreatedAt = now,
        };

        foreach (var ticketType in ticketTypes)
        {
            @event._ticketTypes.Add(TicketType.Create(
                @event.Id, ticketType.Name, ticketType.Price, ticketType.Quantity, ticketType.SalesStart, ticketType.SalesEnd));
        }

        return @event;
    }

    /// <summary>Repository/cache reconstruction only: rebuilds a previously persisted event from its stored identity and fields.</summary>
    public static Event Rehydrate(
        Guid id,
        Guid ownerId,
        EventStatus status,
        string title,
        string description,
        string venue,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string category,
        string city,
        AdmissionMode admissionMode,
        int version,
        DateTimeOffset createdAt,
        string? cancelledReason,
        DateTimeOffset? cancelledAt,
        IReadOnlyCollection<TicketType> ticketTypes)
    {
        var @event = new Event
        {
            Id = id,
            OwnerId = ownerId,
            Status = status,
            Title = title,
            Description = description,
            Venue = venue,
            StartsAt = startsAt,
            EndsAt = endsAt,
            Category = category,
            City = city,
            AdmissionMode = admissionMode,
            Version = version,
            CreatedAt = createdAt,
            CancelledReason = cancelledReason,
            CancelledAt = cancelledAt,
        };

        @event._ticketTypes.AddRange(ticketTypes);
        return @event;
    }

    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    /// <summary>FR-06: only permitted draft fields may be edited, and only while the event is still Draft.</summary>
    public void EditDraft(string title, string description, string venue, DateTimeOffset startsAt, DateTimeOffset endsAt, string category, string city)
    {
        if (Status != EventStatus.Draft)
        {
            throw new InvalidStateTransitionException("Only a Draft event can be edited.");
        }

        if (endsAt <= startsAt)
        {
            throw new DomainValidationException("Event end must be after start.");
        }

        Title = title;
        Description = description;
        Venue = venue;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Category = category;
        City = city;
        Version++;
    }

    /// <summary>FR-06: validates schedule/tickets/capacity again before making the event publicly visible.</summary>
    public void Publish(DateTimeOffset now)
    {
        if (Status != EventStatus.Draft)
        {
            throw new InvalidStateTransitionException("Only a Draft event can be published.");
        }

        if (EndsAt <= StartsAt)
        {
            throw new DomainValidationException("Event end must be after start.");
        }

        if (StartsAt <= now)
        {
            throw new DomainValidationException("Event must start in the future to be published.");
        }

        if (_ticketTypes.Count == 0)
        {
            throw new DomainValidationException("At least one ticket type is required to publish.");
        }

        Status = EventStatus.Published;
        Version++;
    }

    /// <summary>FR-06/FR-23 downstream: cancellation also drives Booking's cancellation and a notification message.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        if (Status == EventStatus.Cancelled)
        {
            throw new InvalidStateTransitionException("Event is already cancelled.");
        }

        Status = EventStatus.Cancelled;
        CancelledReason = reason;
        CancelledAt = now;
        Version++;
    }

    /// <summary>Prototype: deep copy with a new identity, Draft status, and no shared mutable ticket-type collection (FR-09).</summary>
    public Event Clone()
    {
        var clone = new Event
        {
            Id = Guid.NewGuid(),
            OwnerId = OwnerId,
            Status = EventStatus.Draft,
            Title = Title,
            Description = Description,
            Venue = Venue,
            StartsAt = StartsAt,
            EndsAt = EndsAt,
            Category = Category,
            City = City,
            AdmissionMode = AdmissionMode,
            Version = 0,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        foreach (var ticketType in _ticketTypes)
        {
            clone._ticketTypes.Add(ticketType.CloneForEvent(clone.Id));
        }

        return clone;
    }

    /// <summary>Applied to a freshly cloned Draft before it can be published again (new dates must be revalidated).</summary>
    public void Reschedule(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (Status != EventStatus.Draft)
        {
            throw new InvalidStateTransitionException("Only a Draft event can be rescheduled.");
        }

        if (endsAt <= startsAt)
        {
            throw new DomainValidationException("Event end must be after start.");
        }

        StartsAt = startsAt;
        EndsAt = endsAt;
        Version++;
    }
}
