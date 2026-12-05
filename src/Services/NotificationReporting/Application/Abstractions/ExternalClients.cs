namespace EventBooking.NotificationReporting.Application.Abstractions;

public sealed record CatalogUserDto(Guid UserId, string Email, string DisplayName);

public interface ICatalogUserClient
{
    Task<CatalogUserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed record CatalogTicketTypeDto(Guid TicketTypeId, string Name, decimal Price, string Currency);

public sealed record CatalogEventDto(Guid EventId, Guid OwnerId, string Title, IReadOnlyList<CatalogTicketTypeDto> TicketTypes);

public interface ICatalogEventClient
{
    Task<CatalogEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken);
}

public sealed record BookingLookupDto(Guid BookingId, Guid UserId, Guid EventId, string Status);

/// <summary>Resolves a booking's owning user — Booking-originated payloads carry a BookingId but not a UserId or recipient contact.</summary>
public interface IBookingLookupClient
{
    Task<BookingLookupDto?> GetBookingAsync(Guid bookingId, CancellationToken cancellationToken);

    /// <summary>Cascades an organizer's event cancellation into Booking (docs/full-functional-test.md #2
    /// fix): cancels every active booking for the event and refunds the previously-issued ones, since
    /// Catalog itself never calls Booking and this is the one channel N&amp;R already has into it.</summary>
    Task CancelBookingsForEventAsync(Guid eventId, string reason, Guid correlationId, CancellationToken cancellationToken);
}
