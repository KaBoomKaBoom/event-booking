using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Domain.Bookings;
using EventBooking.Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Booking.Infrastructure.Repositories;

public sealed class EfBookingRepository(BookingDbContext dbContext) : IBookingRepository
{
    private static readonly BookingStatus[] ActiveStatuses = [BookingStatus.Reserved, BookingStatus.Issued, BookingStatus.Used];

    public Task<BookingOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Bookings.Include(b => b.Items).Include(b => b.Tickets).FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<BookingOrder?> GetByTicketQrCodeAsync(string qrCode, CancellationToken cancellationToken = default)
    {
        var bookingId = await dbContext.Set<Ticket>().Where(t => t.QrCode == qrCode).Select(t => t.BookingId).FirstOrDefaultAsync(cancellationToken);
        return bookingId == Guid.Empty ? null : await GetByIdAsync(bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingOrder>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .Skip((Math.Max(page, 1) - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    public async Task<int> CountActiveTicketsForUserAsync(Guid userId, Guid eventId, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings
            .Where(b => b.UserId == userId && b.EventId == eventId && ActiveStatuses.Contains(b.Status))
            .SelectMany(b => b.Items)
            .SumAsync(i => i.Quantity, cancellationToken);

    public async Task<IReadOnlyList<BookingOrder>> GetExpiredReservedAsync(DateTimeOffset now, int batchSize, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .Where(b => b.Status == BookingStatus.Reserved && b.ExpiresAt < now)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BookingOrder>> GetActiveByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings
            .Include(b => b.Items)
            .Include(b => b.Tickets)
            .Where(b => b.EventId == eventId && (b.Status == BookingStatus.Reserved || b.Status == BookingStatus.Issued))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(BookingOrder booking, CancellationToken cancellationToken = default) =>
        await dbContext.Bookings.AddAsync(booking, cancellationToken);
}
