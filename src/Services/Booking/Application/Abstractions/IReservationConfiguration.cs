namespace EventBooking.Booking.Application.Abstractions;

public interface IReservationConfiguration
{
    TimeSpan HoldDuration { get; }

    int MaxTicketsPerUserPerEvent { get; }
}
