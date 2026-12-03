using System.Security.Claims;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.NotificationReporting.Application.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.NotificationReporting.Api.Controllers;

/// <summary>
/// 10-notification-reporting-service.md requires "organizer ownership or administrator scope". The
/// Administrator/Organizer role check happens here (via the forwarded identity); per-event ownership for
/// an Organizer caller is enforced inside the handlers, which compare the forwarded caller id against
/// the event's OwnerId once they have it from Catalog.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName, Roles = "Organizer,Administrator")]
public sealed class ReportsController(GetSalesReportHandler salesHandler, GetAttendanceReportHandler attendanceHandler) : ControllerBase
{
    [HttpGet("sales")]
    public async Task<IActionResult> SalesAsync([FromQuery] Guid eventId, [FromQuery] string format, CancellationToken cancellationToken)
    {
        var report = await salesHandler.HandleAsync(new GetSalesReportQuery(eventId, format, CallerId, CallerRole), cancellationToken);
        return File(report.Content, report.ContentType, report.FileName);
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> AttendanceAsync([FromQuery] Guid eventId, [FromQuery] string format, CancellationToken cancellationToken)
    {
        var report = await attendanceHandler.HandleAsync(new GetAttendanceReportQuery(eventId, format, CallerId, CallerRole), cancellationToken);
        return File(report.Content, report.ContentType, report.FileName);
    }

    private Guid CallerId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string CallerRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
}
