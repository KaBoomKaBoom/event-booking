using EventBooking.Booking.Application.Abstractions;

namespace EventBooking.Booking.Infrastructure.Persistence;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
