using EventBooking.Booking.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Booking.Api.Controllers;

/// <summary>
/// Protected internal REST (CLAUDE.md "internal service structure" — never routed by the Gateway;
/// enforced by <c>UseServiceCredentialValidation()</c>, already wired in Program.cs). Lets Notification
/// & Reporting resolve a booking's owning user — the Booking-originated notification payloads
/// (TicketIssued/BookingCancelled/PaymentFailed/RefundCompleted) carry a BookingId but not a UserId or
/// recipient contact, so the consumer needs one REST hop here before it can call Catalog's
/// GET /api/internal/users/{id} for the email address.
/// </summary>
[ApiController]
[Route("api/internal/bookings")]
public sealed class InternalController(IBookingRepository bookingRepository) : ControllerBase
{
    public sealed record BookingLookupResponse(Guid BookingId, Guid UserId, Guid EventId, string Status);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookingLookupResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(id, cancellationToken);
        if (booking is null)
        {
            return NotFound();
        }

        return Ok(new BookingLookupResponse(booking.Id, booking.UserId, booking.EventId, booking.Status.ToString()));
    }
}
