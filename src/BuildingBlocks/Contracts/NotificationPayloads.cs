namespace EventBooking.BuildingBlocks.Contracts;

// Notification message payloads catalogued in docs/implementation/04-shared-contracts-and-messaging.md.
// These carry IDs and display data needed by Notification & Reporting only; they are not persistence
// entities and must never be used to coordinate the booking or payment saga.

/// <summary>Produced by Catalog on successful registration (FR-01).</summary>
public sealed record UserRegisteredPayload(
    Guid UserId,
    string Email,
    string DisplayName,
    NotificationPreferencesSnapshot Preferences);

/// <summary>Produced by Catalog when an organizer or administrator cancels an event.</summary>
public sealed record EventCancelledPayload(
    Guid EventId,
    string Title,
    string Reason,
    DateTimeOffset CancelledAt);

/// <summary>Produced by Booking after the saga transitions a booking Paid -> Issued.</summary>
public sealed record TicketIssuedPayload(
    Guid BookingId,
    Guid EventId,
    Guid TicketId,
    string QrCode,
    Guid TicketTypeId);

/// <summary>One booking line item; carried on cancellation/refund payloads so Notification &amp; Reporting
/// can decrement the right ticket-type's sales count (docs/full-functional-test.md minor issue #1) without
/// a new message type or a REST round trip back to Booking.</summary>
public sealed record TicketLineItem(Guid TicketTypeId, int Quantity);

/// <summary>Produced by Booking on cancellation (attendee/admin-initiated or event-cancellation driven).</summary>
public sealed record BookingCancelledPayload(
    Guid BookingId,
    Guid EventId,
    string Reason,
    bool RefundRequired,
    IReadOnlyList<TicketLineItem> Items);

/// <summary>Produced by Booking when the Payment REST result is a failure during the saga.</summary>
public sealed record PaymentFailedPayload(
    Guid BookingId,
    Guid PaymentId,
    string ReasonCode,
    DateTimeOffset FailedAt);

/// <summary>Produced by Booking after Payment confirms a refund. Sales-count decrement happens from the
/// accompanying <see cref="BookingCancelledPayload"/> instead (it fires for every Issued->Cancelled
/// transition regardless of refund outcome), so this payload does not duplicate <c>Items</c>.</summary>
public sealed record RefundCompletedPayload(
    Guid BookingId,
    Guid PaymentId,
    decimal Amount,
    string Currency,
    DateTimeOffset CompletedAt);

/// <summary>Produced by Booking when a ticket is scanned at the door (docs/full-functional-test.md #4 fix).</summary>
public sealed record TicketScannedPayload(
    Guid BookingId,
    Guid EventId,
    Guid TicketId,
    Guid TicketTypeId,
    DateTimeOffset ScannedAt);

/// <summary>Minimal channel-preference snapshot carried with <see cref="UserRegisteredPayload"/>.</summary>
public sealed record NotificationPreferencesSnapshot(
    bool EmailEnabled,
    bool SmsEnabled,
    bool PushEnabled);
