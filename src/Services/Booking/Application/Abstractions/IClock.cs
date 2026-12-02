namespace EventBooking.Booking.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
