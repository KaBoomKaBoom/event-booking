namespace EventBooking.Booking.Application.Abstractions;

public sealed record CatalogTicketTypeDto(Guid TicketTypeId, string Name, decimal Price, string Currency, int Quantity);

public sealed record CatalogEventDto(Guid EventId, string Title, bool IsPublished, DateTimeOffset StartsAt, IReadOnlyList<CatalogTicketTypeDto> TicketTypes);

/// <summary>Protected internal REST read from Catalog & Identity (CLAUDE.md "Communication and consistency rules"); never cached as authoritative by Booking.</summary>
public interface ICatalogEventClient
{
    Task<CatalogEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken);
}

public sealed record CatalogUserDto(Guid UserId, string Email, string Role, string Status);

public interface ICatalogUserClient
{
    Task<CatalogUserDto?> GetUserAsync(Guid userId, CancellationToken cancellationToken);
}
