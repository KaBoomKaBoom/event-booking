namespace EventBooking.Booking.Domain.Bookings;

/// <summary>The seven lifecycle states CLAUDE.md "Mandatory business invariants" requires; invalid transitions are rejected.</summary>
public enum BookingStatus
{
    Reserved = 0,
    Paid = 1,
    Issued = 2,
    Used = 3,
    Expired = 4,
    Cancelled = 5,
    Refunded = 6,
}

/// <summary>Payment status is a separate state machine from booking status (16-open-questions-and-assumptions.md).</summary>
public enum BookingPaymentStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2,
    Refunded = 3,
}
