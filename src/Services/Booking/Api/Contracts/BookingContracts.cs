namespace EventBooking.Booking.Api.Contracts;

public sealed record ReserveItemRequest(Guid TicketTypeId, int Quantity);

public sealed record ReserveRequest(Guid EventId, List<ReserveItemRequest> Items, string? PromoCode);

public sealed record ReserveResponse(Guid BookingId, string Status, DateTimeOffset ExpiresAt);

public sealed record PayRequest(string ProviderFamily, string ProviderToken, string IdempotencyKey);

public sealed record PayResponse(Guid BookingId, string Status, string? FailureReasonCode);

public sealed record CancelRequest(string Reason);

public sealed record CancelResponse(Guid BookingId, string Status);

public sealed record ScanResponse(Guid TicketId, Guid BookingId, string Status);

public sealed record TicketResponse(Guid TicketId, Guid TicketTypeId, string QrCode, string Status);

public sealed record BookingDetailResponse(
    Guid BookingId, Guid EventId, string Status, string PaymentStatus,
    decimal? Total, string? Currency, DateTimeOffset ExpiresAt, List<TicketResponse> Tickets);
