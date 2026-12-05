using EventBooking.BuildingBlocks.Observability;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Bookings;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Booking.Api.Controllers;

/// <summary>
/// Protected internal REST (CLAUDE.md "internal service structure" — never routed by the Gateway;
/// enforced by <c>UseServiceCredentialValidation()</c>, already wired in Program.cs). Lets Notification
/// & Reporting resolve a booking's owning user — the Booking-originated notification payloads
/// (TicketIssued/BookingCancelled/PaymentFailed/RefundCompleted) carry a BookingId but not a UserId or
/// recipient contact, so the consumer needs one REST hop here before it can call Catalog's
/// GET /api/internal/users/{id} for the email address. Also the single channel Notification & Reporting
/// uses to cascade an organizer's event cancellation into Booking (docs/full-functional-test.md #2 fix)
/// - Catalog never calls Booking directly.
/// </summary>
[ApiController]
[Route("api/internal")]
public sealed class InternalController(IBookingRepository bookingRepository, BookingFacade facade, ICorrelationIdAccessor correlationIdAccessor) : ControllerBase
{
    public sealed record BookingLookupResponse(Guid BookingId, Guid UserId, Guid EventId, string Status);
    public sealed record CancelBookingsForEventRequest(string Reason);

    [HttpGet("bookings/{id:guid}")]
    public async Task<ActionResult<BookingLookupResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(id, cancellationToken);
        if (booking is null)
        {
            return NotFound();
        }

        return Ok(new BookingLookupResponse(booking.Id, booking.UserId, booking.EventId, booking.Status.ToString()));
    }

    [HttpPost("events/{eventId:guid}/cancel-bookings")]
    public async Task<IActionResult> CancelBookingsForEventAsync(Guid eventId, [FromBody] CancelBookingsForEventRequest request, CancellationToken cancellationToken)
    {
        await facade.CancelAllForEventAsync(eventId, request.Reason, correlationIdAccessor.CorrelationId, cancellationToken);
        return NoContent();
    }
}
