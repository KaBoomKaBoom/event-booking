namespace EventBooking.Payment.Application.Abstractions;

public sealed record CatalogEventDto(Guid EventId, Guid OwnerId);

/// <summary>
/// Protected internal REST read from Catalog & Identity, added so the organizer-facing promo-code
/// endpoints can verify event ownership (CLAUDE.md "Communication and consistency rules" — cross-service
/// business data travels through protected internal REST, never a shared database).
/// </summary>
public interface ICatalogEventClient
{
    Task<CatalogEventDto?> GetEventAsync(Guid eventId, CancellationToken cancellationToken);
}
