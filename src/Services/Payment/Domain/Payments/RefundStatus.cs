namespace EventBooking.Payment.Domain.Payments;

public enum RefundStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
}

/// <summary>Chosen by Booking from the event's timing (16-open-questions-and-assumptions.md "Refund policy ownership"); Payment only executes it.</summary>
public enum RefundPolicyKind
{
    Full = 0,
    Partial = 1,
    None = 2,
}
