using System.Text;

namespace EventBooking.NotificationReporting.Application.Reporting.Export;

/// <summary>
/// A real, minimal single-page PDF — not a mislabeled text file. Hand-builds the PDF object/xref
/// structure directly rather than adding a PDF library, consistent with CLAUDE.md's "do not introduce
/// ... frameworks ... without approval". Caps at <see cref="MaxLines"/> lines; a report with more rows
/// is truncated with a notice line rather than attempting real pagination — documented limitation.
/// </summary>
public sealed class PdfReportExporter : ReportExporter
{
    private const int MaxLines = 48;

    protected override string Format(string reportTitle, DateTimeOffset generatedAt, IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyDictionary<string, string>> rows)
    {
        var lines = new List<string>
        {
            reportTitle,
            $"Generated at: {generatedAt:O}",
            string.Join(" | ", columns),
        };

        lines.AddRange(rows.Take(MaxLines - lines.Count - 1).Select(row => string.Join(" | ", columns.Select(column => row.GetValueOrDefault(column, string.Empty)))));

        if (rows.Count > lines.Count - 3)
        {
            lines.Add($"... truncated ({rows.Count} total rows; single-page exporter) ...");
        }

        return string.Join('\n', lines);
    }

    protected override ExportedReport Write(string formatted) =>
        new(BuildPdf(formatted.Split('\n')), "application/pdf", $"report-{Guid.NewGuid():N}.pdf");

    private static byte[] BuildPdf(IReadOnlyList<string> lines)
    {
        var textOps = new StringBuilder();
        textOps.Append("BT /F1 10 Tf 40 750 Td\n");
        foreach (var line in lines)
        {
            textOps.Append($"({EscapePdfText(line)}) Tj 0 -14 Td\n");
        }

        textOps.Append("ET");

        var contentStream = textOps.ToString();
        var contentBytes = Encoding.ASCII.GetBytes(contentStream);

        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /Resources << /Font << /F1 4 0 R >> >> /MediaBox [0 0 612 792] /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {contentBytes.Length} >>\nstream\n{contentStream}\nendstream",
        };

        var buffer = new StringBuilder();
        buffer.Append("%PDF-1.4\n");
        var offsets = new int[objects.Count + 1];

        for (var i = 0; i < objects.Count; i++)
        {
            offsets[i + 1] = Encoding.ASCII.GetByteCount(buffer.ToString());
            buffer.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(buffer.ToString());
        buffer.Append($"xref\n0 {objects.Count + 1}\n");
        buffer.Append("0000000000 65535 f \n");
        for (var i = 1; i <= objects.Count; i++)
        {
            buffer.Append($"{offsets[i]:D10} 00000 n \n");
        }

        buffer.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");

        return Encoding.ASCII.GetBytes(buffer.ToString());
    }

    private static string EscapePdfText(string text) =>
        text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
