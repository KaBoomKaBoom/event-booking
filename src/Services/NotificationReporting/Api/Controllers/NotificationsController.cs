using System.Security.Claims;
using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.NotificationReporting.Api.Contracts;
using EventBooking.NotificationReporting.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.NotificationReporting.Api.Controllers;

/// <summary>
/// In-app notification inbox (derived requirement, not in the source spec's HTTP contract - see
/// docs/components/notification-reporting-service.md). Any authenticated user reads only their own
/// notifications; ownership is rechecked server-side, never trusted from the route alone.
/// </summary>
[ApiController]
[Route("api/notifications")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName)]
public sealed class NotificationsController(
    GetMyNotificationsHandler getMineHandler,
    GetUnreadCountHandler getUnreadCountHandler,
    MarkNotificationReadHandler markReadHandler,
    MarkAllReadHandler markAllReadHandler) : ControllerBase
{
    private Guid CallerUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("mine")]
    public async Task<ActionResult<PagedResult<NotificationSummaryResponse>>> GetMineAsync(
        [FromQuery] int page, [FromQuery] int pageSize, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await getMineHandler.HandleAsync(
            new GetMyNotificationsQuery(CallerUserId, page == 0 ? 1 : page, pageSize == 0 ? 20 : pageSize), cancellationToken);

        var response = items.Select(d => new NotificationSummaryResponse(d.Id, d.Subject, d.Body, d.IsRead, d.DeliveredAt)).ToList();
        return Ok(new PagedResult<NotificationSummaryResponse>(response, page == 0 ? 1 : page, pageSize == 0 ? 20 : pageSize, totalCount));
    }

    [HttpGet("mine/unread-count")]
    public async Task<ActionResult<UnreadCountResponse>> GetUnreadCountAsync(CancellationToken cancellationToken)
    {
        var count = await getUnreadCountHandler.HandleAsync(new GetUnreadCountQuery(CallerUserId), cancellationToken);
        return Ok(new UnreadCountResponse(count));
    }

    [HttpPost("mine/mark-all-read")]
    public async Task<IActionResult> MarkAllReadAsync(CancellationToken cancellationToken)
    {
        await markAllReadHandler.HandleAsync(new MarkAllReadCommand(CallerUserId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkReadAsync(Guid id, CancellationToken cancellationToken)
    {
        await markReadHandler.HandleAsync(new MarkNotificationReadCommand(CallerUserId, id), cancellationToken);
        return NoContent();
    }
}
