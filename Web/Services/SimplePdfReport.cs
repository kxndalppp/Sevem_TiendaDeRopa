using System.Globalization;
using System.Text;

namespace Web.Services;

public static class SimplePdfReport
{
    public static byte[] Create(string title, IEnumerable<string> lines)
    {
        var pageLines = lines.Prepend(title).Select(ToPdfText).ToArray();
        var pages = pageLines.Chunk(52).ToArray();
        var pageReferences = Enumerable.Range(0, pages.Length).Select(index => $"{4 + index * 2} 0 R");
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Kids [{string.Join(' ', pageReferences)}] /Count {pages.Length} >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };

        for (var index = 0; index < pages.Length; index++)
        {
            var pageId = 4 + index * 2;
            var contentId = pageId + 1;
            var content = new StringBuilder("BT\n/F1 10 Tf\n50 790 Td\n");
            foreach (var line in pages[index])
                content.Append('(').Append(Escape(line)).Append(") Tj\n0 -14 Td\n");
            content.Append("ET");
            var stream = Encoding.ASCII.GetBytes(content.ToString());
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentId} 0 R >>");
            objects.Add($"<< /Length {stream.Length} >>\nstream\n{content}\nendstream");
        }

        using var output = new MemoryStream();
        using var writer = new StreamWriter(output, Encoding.ASCII, leaveOpen: true);
        writer.Write("%PDF-1.4\n");
        writer.Flush();
        var offsets = new List<long> { 0 };
        foreach (var pdfObject in objects)
        {
            offsets.Add(output.Position);
            writer.Write($"{offsets.Count} 0 obj\n{pdfObject}\nendobj\n");
            writer.Flush();
        }
        var xrefOffset = output.Position;
        writer.Write($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
            writer.Write(offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
        writer.Write($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");
        writer.Flush();
        return output.ToArray();
    }

    private static string ToPdfText(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            builder.Append(character is >= ' ' and <= '~' ? character : '?');
        }
        return builder.ToString();
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
