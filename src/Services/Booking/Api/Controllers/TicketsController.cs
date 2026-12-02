using EventBooking.BuildingBlocks.Observability;
using EventBooking.Booking.Api.Contracts;
using EventBooking.Booking.Application.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Booking.Api.Controllers;

/// <summary>Ticket scanning (08-booking-service.md "HTTP contract"); restricted to organizer/admin roles — service-level recheck per CLAUDE.md "Gateway authentication does not replace service-level authorization".</summary>
[ApiController]
[Route("api/tickets")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName, Roles = "Organizer,Administrator")]
public sealed class TicketsController(BookingFacade facade, ICorrelationIdAccessor correlationIdAccessor) : ControllerBase
{
    [HttpPost("{code}/scan")]
    public async Task<ActionResult<ScanResponse>> ScanAsync(string code, CancellationToken cancellationToken)
    {
        var result = await facade.ScanTicketAsync(new ScanTicketCommand(code, correlationIdAccessor.CorrelationId), cancellationToken);
        return Ok(new ScanResponse(result.TicketId, result.BookingId, result.Status));
    }
}
