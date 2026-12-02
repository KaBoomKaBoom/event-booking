using EventBooking.Payment.Application.Abstractions;

namespace EventBooking.Payment.Infrastructure.Persistence;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
