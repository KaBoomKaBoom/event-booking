using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Domain.Reporting;
using EventBooking.NotificationReporting.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.NotificationReporting.Infrastructure.Repositories;

public sealed class EfSalesProjectionRepository(NotificationDbContext dbContext) : ISalesProjectionRepository
{
    public async Task<SalesProjection> GetOrCreateAsync(Guid eventId, Guid ticketTypeId, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.SalesProjections.FirstOrDefaultAsync(p => p.EventId == eventId && p.TicketTypeId == ticketTypeId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = SalesProjection.CreateEmpty(eventId, ticketTypeId, DateTimeOffset.UtcNow);
        await dbContext.SalesProjections.AddAsync(created, cancellationToken);
        return created;
    }

    public async Task<IReadOnlyList<SalesProjection>> ListByEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        await dbContext.SalesProjections.Where(p => p.EventId == eventId).ToListAsync(cancellationToken);
}

public sealed class EfAttendanceProjectionRepository(NotificationDbContext dbContext) : IAttendanceProjectionRepository
{
    public async Task<AttendanceProjection> GetOrCreateAsync(Guid eventId, Guid ticketTypeId, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.AttendanceProjections.FirstOrDefaultAsync(p => p.EventId == eventId && p.TicketTypeId == ticketTypeId, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = AttendanceProjection.CreateEmpty(eventId, ticketTypeId, DateTimeOffset.UtcNow);
        await dbContext.AttendanceProjections.AddAsync(created, cancellationToken);
        return created;
    }

    public async Task<IReadOnlyList<AttendanceProjection>> ListByEventAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        await dbContext.AttendanceProjections.Where(p => p.EventId == eventId).ToListAsync(cancellationToken);
}
