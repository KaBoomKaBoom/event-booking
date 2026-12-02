using System.Security.Claims;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.Booking.Api.Contracts;
using EventBooking.Booking.Application.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Booking.Api.Controllers;

/// <summary>Public booking endpoints (08-booking-service.md "HTTP contract"); caller identity comes from the Gateway-forwarded headers (ForwardedIdentityAuthenticationHandler).</summary>
[ApiController]
[Route("api/bookings")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName)]
public sealed class BookingsController(BookingFacade facade, ICorrelationIdAccessor correlationIdAccessor) : ControllerBase
{
    private Guid CallerUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private bool CallerIsAdmin => User.FindFirstValue(ClaimTypes.Role) == "Administrator";

    [HttpPost]
    public async Task<ActionResult<ReserveResponse>> ReserveAsync([FromBody] ReserveRequest request, CancellationToken cancellationToken)
    {
        var result = await facade.ReserveAsync(
            new ReserveCommand(
                CallerUserId, request.EventId,
                request.Items.Select(i => new ReserveItemInput(i.TicketTypeId, i.Quantity)).ToList(),
                request.PromoCode, correlationIdAccessor.CorrelationId),
            cancellationToken);

        return Ok(new ReserveResponse(result.BookingId, result.Status, result.ExpiresAt));
    }

    [HttpPost("{id:guid}/pay")]
    public async Task<ActionResult<PayResponse>> PayAsync(Guid id, [FromBody] PayRequest request, CancellationToken cancellationToken)
    {
        var result = await facade.ConfirmPaymentAsync(
            new ConfirmPaymentCommand(id, CallerUserId, request.ProviderFamily, request.ProviderToken, request.IdempotencyKey, correlationIdAccessor.CorrelationId),
            cancellationToken);

        return Ok(new PayResponse(result.BookingId, result.Status, result.FailureReasonCode));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<BookingSummaryDto>>> MineAsync([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await facade.GetMineAsync(CallerUserId, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BookingDetailResponse>> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await facade.GetDetailAsync(id, CallerUserId, CallerIsAdmin, cancellationToken);
        return Ok(new BookingDetailResponse(
            result.BookingId, result.EventId, result.Status, result.PaymentStatus, result.Total, result.Currency, result.ExpiresAt,
            result.Tickets.Select(t => new TicketResponse(t.TicketId, t.TicketTypeId, t.QrCode, t.Status)).ToList()));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<CancelResponse>> CancelAsync(Guid id, [FromBody] CancelRequest request, CancellationToken cancellationToken)
    {
        var result = await facade.CancelAsync(
            new CancelBookingCommand(id, CallerUserId, request.Reason, correlationIdAccessor.CorrelationId), CallerIsAdmin, cancellationToken);

        return Ok(new CancelResponse(result.BookingId, result.Status));
    }
}
