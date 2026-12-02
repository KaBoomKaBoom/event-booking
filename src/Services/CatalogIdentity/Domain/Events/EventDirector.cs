using EventBooking.CatalogIdentity.Domain.Common;

namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>
/// Builder director: canned recipes for the two admission shapes organizers pick most often, so callers
/// do not repeat the same step sequence (docs/implementation/17-design-patterns.md #1).
/// </summary>
public static class EventDirector
{
    /// <summary>General-admission event with a single ticket type covering the whole sales window.</summary>
    public static Event BuildGeneralAdmissionEvent(
        IEventBuilder builder,
        Guid ownerId,
        string title,
        string description,
        string venue,
        string category,
        string city,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string ticketTypeName,
        Money ticketPrice,
        int capacity,
        DateTimeOffset now) =>
        builder
            .ForOwner(ownerId)
            .WithTitle(title)
            .WithDescription(description)
            .WithVenue(venue)
            .WithCategory(category)
            .WithCity(city)
            .WithSchedule(startsAt, endsAt)
            .WithAdmissionMode(AdmissionMode.GeneralAdmission)
            .AddTicketType(ticketTypeName, ticketPrice, capacity, now, startsAt)
            .Build(now);

    /// <summary>Numbered-seats event with separate Standard/VIP tiers.</summary>
    public static Event BuildNumberedSeatsEvent(
        IEventBuilder builder,
        Guid ownerId,
        string title,
        string description,
        string venue,
        string category,
        string city,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Money standardPrice,
        int standardQuantity,
        Money vipPrice,
        int vipQuantity,
        DateTimeOffset now) =>
        builder
            .ForOwner(ownerId)
            .WithTitle(title)
            .WithDescription(description)
            .WithVenue(venue)
            .WithCategory(category)
            .WithCity(city)
            .WithSchedule(startsAt, endsAt)
            .WithAdmissionMode(AdmissionMode.NumberedSeats)
            .AddTicketType("Standard", standardPrice, standardQuantity, now, startsAt)
            .AddTicketType("VIP", vipPrice, vipQuantity, now, startsAt)
            .Build(now);
}
