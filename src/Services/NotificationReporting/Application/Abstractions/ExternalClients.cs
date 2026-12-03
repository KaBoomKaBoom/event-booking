namespace EventBooking.NotificationReporting.Application.Abstractions;

public sealed record CatalogUserDto(Guid UserId, string Email, string DisplayName);

public interface ICatalogUserClient
{
    Task<CatalogUserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed record CatalogEventDto(Guid EventId, Guid OwnerId, string Title);

public interface ICatalogEventClient
{
    Task<CatalogEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken);
}

public sealed record BookingLookupDto(Guid BookingId, Guid UserId, Guid EventId, string Status);

/// <summary>Resolves a booking's owning user — Booking-originated payloads carry a BookingId but not a UserId or recipient contact.</summary>
public interface IBookingLookupClient
{
    Task<BookingLookupDto?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken);
}
