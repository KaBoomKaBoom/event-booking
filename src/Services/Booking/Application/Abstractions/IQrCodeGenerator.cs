namespace EventBooking.Booking.Application.Abstractions;

/// <summary>Produces a globally-unique opaque code; the frontend renders it as a QR/ticket fallback, not Booking.</summary>
public interface IQrCodeGenerator
{
    string NewCode(Guid ticketTypeId);
}
