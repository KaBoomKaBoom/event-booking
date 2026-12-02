using EventBooking.Booking.Domain.Bookings;

namespace EventBooking.Booking.Application.Abstractions;

public interface IBookingRepository
{
    Task<BookingOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BookingOrder?> GetByTicketQrCodeAsync(string qrCode, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingOrder>> GetByUserIdAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<int> CountActiveTicketsForUserAsync(Guid userId, Guid eventId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingOrder>> GetExpiredReservedAsync(DateTimeOffset now, int batchSize, CancellationToken cancellationToken = default);

    Task AddAsync(BookingOrder booking, CancellationToken cancellationToken = default);
}
