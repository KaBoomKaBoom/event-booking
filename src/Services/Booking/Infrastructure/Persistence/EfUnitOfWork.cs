using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Common;
using EventBooking.Booking.Domain.Bookings;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Booking.Infrastructure.Persistence;

/// <summary>Translates EF's <c>DbUpdateConcurrencyException</c> so Application never references EF directly.</summary>
public sealed class EfUnitOfWork(BookingDbContext dbContext) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Tickets are created by IssueTickets() and added to an already-tracked BookingOrder's
        // Tickets collection (the booking was loaded via GetByIdAsync, not Add()). Because Ticket.Id
        // is a client-assigned, non-default Guid by the time EF's change tracker first sees it via
        // navigation fixup, EF's default convention assumes the row already exists: it tracks the new
        // ticket as Modified with every property (including the immutable QrCode) flagged as changed,
        // rather than as Added. The resulting UPDATE matches zero rows (the ticket was never inserted)
        // and EF surfaces that as a DbUpdateConcurrencyException even though nothing actually
        // conflicted. A genuine ticket update (Scan()) only ever changes Status/ScannedAt - QrCode is
        // immutable once issued - so "QrCode flagged modified" reliably means "phantom new entity",
        // never a real update, and is safe to reclassify as Added.
        foreach (var entry in dbContext.ChangeTracker.Entries<Ticket>())
        {
            if (entry.State == EntityState.Modified && entry.Property(nameof(Ticket.QrCode)).IsModified)
            {
                entry.State = EntityState.Added;
            }
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException("The booking or its inventory was modified concurrently.");
        }
    }

    public void ClearTracking() => dbContext.ChangeTracker.Clear();
}
