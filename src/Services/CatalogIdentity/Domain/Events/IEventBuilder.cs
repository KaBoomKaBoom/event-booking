using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>Builder pattern: step-wise, validated construction of an <see cref="Event"/> aggregate (FR-06/FR-07).</summary>
public interface IEventBuilder
{
    IEventBuilder ForOwner(Guid ownerId);
    IEventBuilder WithTitle(string title);
    IEventBuilder WithDescription(string description);
    IEventBuilder WithVenue(string venue);
    IEventBuilder WithSchedule(DateTimeOffset startsAt, DateTimeOffset endsAt);
    IEventBuilder WithCategory(string category);
    IEventBuilder WithCity(string city);
    IEventBuilder WithAdmissionMode(AdmissionMode admissionMode);
    IEventBuilder AddTicketType(string name, Money price, int quantity, DateTimeOffset salesStart, DateTimeOffset salesEnd);
    Event Build(DateTimeOffset now);
}
