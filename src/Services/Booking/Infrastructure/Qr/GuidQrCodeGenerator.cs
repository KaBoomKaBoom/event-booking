using EventBooking.Booking.Application.Abstractions;

namespace EventBooking.Booking.Infrastructure.Qr;

/// <summary>
/// Produces a globally-unique opaque code; rendering it as a scannable QR image is a frontend concern
/// (CLAUDE.md "accessible QR/ticket fallback content"), not Booking's.
/// </summary>
public sealed class GuidQrCodeGenerator : IQrCodeGenerator
{
    public string NewCode(Guid ticketTypeId) => $"TKT-{Guid.NewGuid():N}".ToUpperInvariant();
}
