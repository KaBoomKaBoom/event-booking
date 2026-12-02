namespace EventBooking.NotificationReporting.Application.Reporting.Export;

public sealed record ExportedReport(byte[] Content, string ContentType, string FileName);

/// <summary>
/// Template Method (17-design-patterns.md #14): <see cref="Export"/> fixes the LoadData/Transform steps
/// (rows arrive already queried from the projection repositories, so both are identity hooks here —
/// still real, overridable steps, just not overridden by either concrete exporter); CSV and PDF
/// exporters each override only Format/Write.
/// </summary>
public abstract class ReportExporter
{
    public ExportedReport Export(string reportTitle, DateTimeOffset generatedAt, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
    {
        var loaded = LoadData(rows);
        var transformed = Transform(loaded);
        var formatted = Format(reportTitle, generatedAt, columns, transformed);
        return Write(formatted);
    }

    protected virtual IReadOnlyList<IReadOnlyDictionary<string, string>> LoadData(IReadOnlyList<IReadOnlyDictionary<string, string>> rows) => rows;

    protected virtual IReadOnlyList<IReadOnlyDictionary<string, string>> Transform(IReadOnlyList<IReadOnlyDictionary<string, string>> rows) => rows;

    protected abstract string Format(string reportTitle, DateTimeOffset generatedAt, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyDictionary<string, string>> rows);

    protected abstract ExportedReport Write(string formatted);
}
