namespace EventBooking.NotificationReporting.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
