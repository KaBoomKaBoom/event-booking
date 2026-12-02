using EventBooking.NotificationReporting.Application.Abstractions;

namespace EventBooking.NotificationReporting.Infrastructure.Persistence;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
