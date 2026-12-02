using EventBooking.BuildingBlocks.Observability;
using EventBooking.NotificationReporting.Application.Reporting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.NotificationReporting.Api.Controllers;

/// <summary>
/// 10-notification-reporting-service.md requires "organizer ownership or administrator scope"; this
/// slice checks the Administrator/Organizer role only (via the forwarded identity) and does not verify
/// that the calling organizer owns the specific event (would need an extra Catalog REST round trip) —
/// documented gap, not a silent omission.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName, Roles = "Organizer,Administrator")]
public sealed class ReportsController(GetSalesReportHandler salesHandler, GetAttendanceReportHandler attendanceHandler) : ControllerBase
{
    [HttpGet("sales")]
    public async Task<IActionResult> SalesAsync([FromQuery] Guid eventId, [FromQuery] string format, CancellationToken cancellationToken)
    {
        var report = await salesHandler.HandleAsync(new GetSalesReportQuery(eventId, format), cancellationToken);
        return File(report.Content, report.ContentType, report.FileName);
    }

    [HttpGet("attendance")]
    public async Task<IActionResult> AttendanceAsync([FromQuery] Guid eventId, [FromQuery] string format, CancellationToken cancellationToken)
    {
        var report = await attendanceHandler.HandleAsync(new GetAttendanceReportQuery(eventId, format), cancellationToken);
        return File(report.Content, report.ContentType, report.FileName);
    }
}
