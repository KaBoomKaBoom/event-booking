using EventBooking.CatalogIdentity.Application.Events.Queries;
using EventBooking.CatalogIdentity.Application.Users.Queries;
using EventBooking.CatalogIdentity.Domain.Users;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.CatalogIdentity.Api.Controllers;

/// <summary>
/// Protected internal REST surface (CLAUDE.md "Communication and consistency rules"): the Gateway's
/// session-validation forwarding, and the event/user reads Booking's saga chain needs. Reached only
/// behind the service-credential check; the Gateway never routes these.
/// </summary>
[ApiController]
[Route("api/internal")]
public sealed class InternalController(
    ValidateSessionHandler validateSessionHandler, GetUserSummaryHandler userSummaryHandler, GetEventDetailHandler eventDetailHandler)
    : ControllerBase
{
    public sealed record ValidateSessionRequest(string RawSessionToken);

    [HttpPost("sessions/validate")]
    public async Task<ActionResult<SessionValidationResult>> ValidateSessionAsync([FromBody] ValidateSessionRequest request, CancellationToken cancellationToken)
    {
        var result = await validateSessionHandler.HandleAsync(new ValidateSessionQuery(request.RawSessionToken), cancellationToken);
        return Ok(result);
    }

    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<UserSummaryDto>> GetUserAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await userSummaryHandler.HandleAsync(new GetUserSummaryQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("events/{id:guid}")]
    public async Task<ActionResult<EventDetailDto>> GetEventAsync(Guid id, CancellationToken cancellationToken)
    {
        // Full visibility regardless of event status: reached only behind the service-credential check
        // (protected internal endpoint), so the caller is always a trusted internal service, never an
        // end user — the anonymous/Published-only visibility rule does not apply here.
        var result = await eventDetailHandler.HandleAsync(new GetEventDetailQuery(id, CallerUserId: null, CallerRole: UserRole.Administrator), cancellationToken);
        return Ok(result);
    }
}
