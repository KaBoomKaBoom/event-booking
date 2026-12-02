using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Domain.Inventory;
using EventBooking.Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Booking.Infrastructure.Repositories;

public sealed class EfInventoryRepository(BookingDbContext dbContext) : IInventoryRepository
{
    public Task<InventoryBucket?> GetByTicketTypeAsync(Guid eventId, Guid ticketTypeId, CancellationToken cancellationToken = default) =>
        dbContext.InventoryBuckets.FirstOrDefaultAsync(b => b.EventId == eventId && b.TicketTypeId == ticketTypeId, cancellationToken);

    public async Task<IReadOnlyList<InventoryBucket>> GetByTicketTypesAsync(Guid eventId, IReadOnlyCollection<Guid> ticketTypeIds, CancellationToken cancellationToken = default) =>
        await dbContext.InventoryBuckets
            .Where(b => b.EventId == eventId && ticketTypeIds.Contains(b.TicketTypeId))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(InventoryBucket bucket, CancellationToken cancellationToken = default) =>
        await dbContext.InventoryBuckets.AddAsync(bucket, cancellationToken);
}
