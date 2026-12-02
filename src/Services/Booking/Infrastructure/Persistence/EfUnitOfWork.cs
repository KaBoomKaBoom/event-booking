using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Booking.Infrastructure.Persistence;

/// <summary>Translates EF's <c>DbUpdateConcurrencyException</c> so Application never references EF directly.</summary>
public sealed class EfUnitOfWork(BookingDbContext dbContext) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException("The booking or its inventory was modified concurrently.");
        }
    }
}
