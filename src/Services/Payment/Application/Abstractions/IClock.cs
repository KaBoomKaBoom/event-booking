namespace EventBooking.Payment.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
