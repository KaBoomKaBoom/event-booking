using EventBooking.Booking.Domain.Common;

namespace EventBooking.Booking.Domain.Bookings;

/// <summary>
/// State pattern (17-design-patterns.md #2): each state knows exactly which transitions are legal from
/// it. <see cref="Booking"/> never branches on <c>Status</c> itself to decide legality — it always asks
/// the current state object, so a new illegal transition cannot be added without touching this file.
/// </summary>
public interface IBookingState
{
    BookingStatus Status { get; }

    bool CanTransitionTo(BookingStatus target);
}

public sealed class ReservedState : IBookingState
{
    public BookingStatus Status => BookingStatus.Reserved;

    public bool CanTransitionTo(BookingStatus target) => target is BookingStatus.Paid or BookingStatus.Expired or BookingStatus.Cancelled;
}

public sealed class PaidState : IBookingState
{
    public BookingStatus Status => BookingStatus.Paid;

    public bool CanTransitionTo(BookingStatus target) => target is BookingStatus.Issued or BookingStatus.Cancelled;
}

public sealed class IssuedState : IBookingState
{
    public BookingStatus Status => BookingStatus.Issued;

    public bool CanTransitionTo(BookingStatus target) => target is BookingStatus.Used or BookingStatus.Cancelled or BookingStatus.Refunded;
}

public sealed class UsedState : IBookingState
{
    public BookingStatus Status => BookingStatus.Used;

    public bool CanTransitionTo(BookingStatus target) => target is BookingStatus.Refunded;
}

public sealed class ExpiredState : IBookingState
{
    public BookingStatus Status => BookingStatus.Expired;

    public bool CanTransitionTo(BookingStatus target) => false;
}

public sealed class CancelledState : IBookingState
{
    public BookingStatus Status => BookingStatus.Cancelled;

    public bool CanTransitionTo(BookingStatus target) => target is BookingStatus.Refunded;
}

public sealed class RefundedState : IBookingState
{
    public BookingStatus Status => BookingStatus.Refunded;

    public bool CanTransitionTo(BookingStatus target) => false;
}

public static class BookingStateRegistry
{
    private static readonly Dictionary<BookingStatus, IBookingState> States = new()
    {
        [BookingStatus.Reserved] = new ReservedState(),
        [BookingStatus.Paid] = new PaidState(),
        [BookingStatus.Issued] = new IssuedState(),
        [BookingStatus.Used] = new UsedState(),
        [BookingStatus.Expired] = new ExpiredState(),
        [BookingStatus.Cancelled] = new CancelledState(),
        [BookingStatus.Refunded] = new RefundedState(),
    };

    public static IBookingState For(BookingStatus status) =>
        States.TryGetValue(status, out var state) ? state : throw new DomainValidationException($"Unknown booking status '{status}'.");
}
