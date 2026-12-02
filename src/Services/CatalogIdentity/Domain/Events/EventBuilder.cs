using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>
/// Concrete Builder. Collects steps in memory and defers every invariant check to <see cref="Build"/>,
/// which is the only path that can produce a valid <see cref="Event"/> (docs/implementation/17-design-patterns.md #1).
/// </summary>
public sealed class EventBuilder : IEventBuilder
{
    private readonly List<(string Name, Money Price, int Quantity, DateTimeOffset SalesStart, DateTimeOffset SalesEnd)> _ticketTypes = [];

    private Guid? _ownerId;
    private string? _title;
    private string? _description;
    private string? _venue;
    private DateTimeOffset? _startsAt;
    private DateTimeOffset? _endsAt;
    private string? _category;
    private string? _city;
    private AdmissionMode _admissionMode = AdmissionMode.GeneralAdmission;

    public IEventBuilder ForOwner(Guid ownerId)
    {
        _ownerId = ownerId;
        return this;
    }

    public IEventBuilder WithTitle(string title)
    {
        _title = title;
        return this;
    }

    public IEventBuilder WithDescription(string description)
    {
        _description = description;
        return this;
    }

    public IEventBuilder WithVenue(string venue)
    {
        _venue = venue;
        return this;
    }

    public IEventBuilder WithSchedule(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        _startsAt = startsAt;
        _endsAt = endsAt;
        return this;
    }

    public IEventBuilder WithCategory(string category)
    {
        _category = category;
        return this;
    }

    public IEventBuilder WithCity(string city)
    {
        _city = city;
        return this;
    }

    public IEventBuilder WithAdmissionMode(AdmissionMode admissionMode)
    {
        _admissionMode = admissionMode;
        return this;
    }

    public IEventBuilder AddTicketType(string name, Money price, int quantity, DateTimeOffset salesStart, DateTimeOffset salesEnd)
    {
        _ticketTypes.Add((name, price, quantity, salesStart, salesEnd));
        return this;
    }

    public Event Build(DateTimeOffset now)
    {
        if (_ownerId is null)
        {
            throw new DomainValidationException("Event owner is required.");
        }

        if (string.IsNullOrWhiteSpace(_title))
        {
            throw new DomainValidationException("Event title is required.");
        }

        if (string.IsNullOrWhiteSpace(_venue))
        {
            throw new DomainValidationException("Event venue is required.");
        }

        if (_startsAt is null || _endsAt is null)
        {
            throw new DomainValidationException("Event schedule is required.");
        }

        if (_endsAt <= _startsAt)
        {
            throw new DomainValidationException("Event end must be after start.");
        }

        if (string.IsNullOrWhiteSpace(_category))
        {
            throw new DomainValidationException("Event category is required.");
        }

        if (string.IsNullOrWhiteSpace(_city))
        {
            throw new DomainValidationException("Event city is required.");
        }

        return Event.CreateDraft(
            _ownerId.Value,
            _title,
            _description ?? string.Empty,
            _venue,
            _startsAt.Value,
            _endsAt.Value,
            _category,
            _city,
            _admissionMode,
            _ticketTypes,
            now);
    }
}
