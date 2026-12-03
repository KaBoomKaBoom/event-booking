using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Application.Common;
using EventBooking.NotificationReporting.Application.Reporting.Export;

namespace EventBooking.NotificationReporting.Application.Reporting;

public sealed record GetSalesReportQuery(Guid EventId, string Format, Guid CallerId, string CallerRole);

public sealed class GetSalesReportHandler(
    ISalesProjectionRepository salesRepository, ICatalogEventClient catalogEventClient, IClock clock)
{
    public async Task<ExportedReport> HandleAsync(GetSalesReportQuery query, CancellationToken cancellationToken)
    {
        var @event = await catalogEventClient.GetEventAsync(query.EventId, cancellationToken)
            ?? throw new ResourceNotFoundException("Event not found.");

        if (query.CallerRole != "Administrator" && @event.OwnerId != query.CallerId)
        {
            throw new ForbiddenException("You do not own this event.");
        }

        var projections = await salesRepository.ListByEventAsync(query.EventId, cancellationToken);
        var columns = new[] { "TicketTypeId", "TicketsSold", "LastUpdatedAt" };
        var rows = projections
            .Select(p => (IReadOnlyDictionary<string, string>)new Dictionary<string, string>
            {
                ["TicketTypeId"] = p.TicketTypeId.ToString(),
                ["TicketsSold"] = p.TicketsSold.ToString(),
                ["LastUpdatedAt"] = p.LastUpdatedAt.ToString("O"),
            })
            .ToList();

        var exporter = ReportExporterFactory.Create(query.Format);
        return exporter.Export($"Sales report — {@event.Title}", clock.UtcNow, columns, rows);
    }
}

public static class ReportExporterFactory
{
    public static ReportExporter Create(string format) => format.ToLowerInvariant() switch
    {
        "csv" => new CsvReportExporter(),
        "pdf" => new PdfReportExporter(),
        _ => throw new ValidationFailedException($"Unsupported export format '{format}'; use 'csv' or 'pdf'."),
    };
}
