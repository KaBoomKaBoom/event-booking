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

/// <summary>Produced by Booking on cancellation (attendee/admin-initiated or event-cancellation driven).</summary>
public sealed record BookingCancelledPayload(
    Guid BookingId,
    Guid EventId,
    string Reason,
    bool RefundRequired);

/// <summary>Produced by Booking when the Payment REST result is a failure during the saga.</summary>
public sealed record PaymentFailedPayload(
    Guid BookingId,
    Guid PaymentId,
    string ReasonCode,
    DateTimeOffset FailedAt);

/// <summary>Produced by Booking after Payment confirms a refund.</summary>
public sealed record RefundCompletedPayload(
    Guid BookingId,
    Guid PaymentId,
    decimal Amount,
    string Currency,
    DateTimeOffset CompletedAt);

/// <summary>Minimal channel-preference snapshot carried with <see cref="UserRegisteredPayload"/>.</summary>
public sealed record NotificationPreferencesSnapshot(
    bool EmailEnabled,
    bool SmsEnabled,
    bool PushEnabled);
