using EventBooking.Booking.Domain.Bookings;

namespace EventBooking.Booking.Application.Abstractions;

public interface IBookingRepository
{
    Task<BookingOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BookingOrder?> GetByTicketQrCodeAsync(string qrCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingOrder>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<int> CountActiveTicketsForUserAsync(Guid userId, Guid eventId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingOrder>> GetExpiredReservedAsync(DateTimeOffset now, int batchSize, CancellationToken cancellationToken = default);

    /// <summary>Reserved/Issued bookings for an event (docs/full-functional-test.md #2 fix) - the set an
    /// event-cancellation cascade must act on. Used, Cancelled, Expired, and Refunded bookings are already
    /// settled and are left alone.</summary>
    Task<IReadOnlyList<BookingOrder>> GetActiveByEventIdAsync(Guid eventId, CancellationToken cancellationToken = default);

    Task AddAsync(BookingOrder booking, CancellationToken cancellationToken = default);
}
