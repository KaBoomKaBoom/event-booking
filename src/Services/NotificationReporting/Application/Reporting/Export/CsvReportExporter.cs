using System.Text;

namespace EventBooking.NotificationReporting.Application.Reporting.Export;

public sealed class CsvReportExporter : ReportExporter
{
    protected override string Format(string reportTitle, DateTimeOffset generatedAt, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"# {reportTitle}");
        builder.AppendLine($"# Generated at: {generatedAt:O}");
        builder.AppendLine(string.Join(',', columns.Select(Escape)));

        foreach (var row in rows)
        {
            builder.AppendLine(string.Join(',', columns.Select(column => Escape(row.GetValueOrDefault(column, string.Empty)))));
        }

        return builder.ToString();
    }

    protected override ExportedReport Write(string formatted) =>
        new(Encoding.UTF8.GetBytes(formatted), "text/csv", $"report-{Guid.NewGuid():N}.csv");

    private static string Escape(string value) =>
        value.Contains(',') || value.Contains('"')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
