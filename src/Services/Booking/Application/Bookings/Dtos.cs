namespace EventBooking.Booking.Application.Bookings;

public sealed record ReserveItemInput(Guid TicketTypeId, int Quantity);

public sealed record ReserveCommand(
    Guid UserId, Guid EventId, IReadOnlyList<ReserveItemInput> Items, string? PromoCode, Guid CorrelationId);

public sealed record ReserveResult(Guid BookingId, string Status, DateTimeOffset ExpiresAt);

public sealed record ConfirmPaymentCommand(
    Guid BookingId, Guid CallerUserId, string ProviderFamily, string ProviderToken, string IdempotencyKey, Guid CorrelationId);

public sealed record ConfirmPaymentResult(Guid BookingId, string Status, string? FailureReasonCode);

public sealed record CancelBookingCommand(Guid BookingId, Guid CallerUserId, string Reason, Guid CorrelationId);

public sealed record CancelBookingResult(Guid BookingId, string Status);

public sealed record ScanTicketCommand(string QrCode, Guid CorrelationId);

public sealed record ScanTicketResult(Guid TicketId, Guid BookingId, string Status);

public sealed record BookingSummaryDto(Guid BookingId, Guid EventId, string? EventTitle, string Status, decimal? Total, string? Currency, DateTimeOffset ExpiresAt);

public sealed record TicketDto(Guid TicketId, Guid TicketTypeId, string QrCode, string Status);

public sealed record BookingDetailDto(
    Guid BookingId, Guid UserId, Guid EventId, string Status, string PaymentStatus,
    decimal? Total, string? Currency, DateTimeOffset ExpiresAt, IReadOnlyList<TicketDto> Tickets);
