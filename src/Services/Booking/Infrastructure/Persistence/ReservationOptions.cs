using EventBooking.Booking.Application.Abstractions;

namespace EventBooking.Booking.Infrastructure.Persistence;

public sealed class ReservationOptions
{
    public const string SectionName = "Reservation";

    public int DefaultHoldMinutes { get; set; } = 10;
    public int MaxTicketsPerUserPerEvent { get; set; } = 6;
}

public sealed class ReservationConfiguration(Microsoft.Extensions.Options.IOptions<ReservationOptions> options) : IReservationConfiguration
{
    public TimeSpan HoldDuration => TimeSpan.FromMinutes(options.Value.DefaultHoldMinutes);
    public int MaxTicketsPerUserPerEvent => options.Value.MaxTicketsPerUserPerEvent;
}
