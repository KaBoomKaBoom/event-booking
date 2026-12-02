using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Application.Common;
using EventBooking.NotificationReporting.Application.Reporting.Export;

namespace EventBooking.NotificationReporting.Application.Reporting;

public sealed record GetAttendanceReportQuery(Guid EventId, string Format);

/// <summary>TicketsScanned is always 0 in this slice — see Domain/Reporting/AttendanceProjection.cs for the documented gap.</summary>
public sealed class GetAttendanceReportHandler(
    IAttendanceProjectionRepository attendanceRepository, ICatalogEventClient catalogEventClient, IClock clock)
{
    public async Task<ExportedReport> HandleAsync(GetAttendanceReportQuery query, CancellationToken cancellationToken)
    {
        var @event = await catalogEventClient.GetEventAsync(query.EventId, cancellationToken)
            ?? throw new ResourceNotFoundException("Event not found.");

        var projections = await attendanceRepository.ListByEventAsync(query.EventId, cancellationToken);
        var columns = new[] { "TicketTypeId", "TicketsIssued", "TicketsScanned", "LastUpdatedAt" };
        var rows = projections
            .Select(p => (IReadOnlyDictionary<string, string>)new Dictionary<string, string>
            {
                ["TicketTypeId"] = p.TicketTypeId.ToString(),
                ["TicketsIssued"] = p.TicketsIssued.ToString(),
                ["TicketsScanned"] = p.TicketsScanned.ToString(),
                ["LastUpdatedAt"] = p.LastUpdatedAt.ToString("O"),
            })
            .ToList();

        var exporter = ReportExporterFactory.Create(query.Format);
        return exporter.Export($"Attendance report — {@event.Title}", clock.UtcNow, columns, rows);
    }
}
