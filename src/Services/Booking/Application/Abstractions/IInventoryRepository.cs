using EventBooking.Booking.Domain.Inventory;

namespace EventBooking.Booking.Application.Abstractions;

public interface IInventoryRepository
{
    Task<InventoryBucket?> GetByTicketTypeAsync(Guid eventId, Guid ticketTypeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryBucket>> GetByTicketTypesAsync(Guid eventId, IReadOnlyCollection<Guid> ticketTypeIds, CancellationToken cancellationToken = default);

    Task AddAsync(InventoryBucket bucket, CancellationToken cancellationToken = default);
}
