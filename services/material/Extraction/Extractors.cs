using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Ayence.Material.Extraction;

public interface ITextExtractor
{
    bool Handles(string contentType);
    Task<IReadOnlyList<string>> ExtractAsync(Stream content, CancellationToken ct);
}

public static class Extractors
{
    private static readonly Dictionary<string, string> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".txt"] = "text/plain",
        [".md"] = "text/markdown",
        [".markdown"] = "text/markdown",
        [".docx"] = OfficeExtractor.Docx,
        [".pptx"] = OfficeExtractor.Pptx,
    };

    public static string AcceptedList => string.Join(", ", ByExtension.Keys);

    public static string? ContentTypeFor(string fileName) =>
        ByExtension.TryGetValue(Path.GetExtension(fileName), out var type) ? type : null;

    public static string Clean(string s) => s.Replace("\0", "").Replace("\r\n", "\n").Trim();
}

public sealed class PdfExtractor : ITextExtractor
{
    public bool Handles(string contentType) => contentType == "application/pdf";

    public async Task<IReadOnlyList<string>> ExtractAsync(Stream content, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        ms.Position = 0;
        using var doc = PdfDocument.Open(ms);
        var pages = new List<string>(doc.NumberOfPages);
        foreach (var page in doc.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            pages.Add(Extractors.Clean(ContentOrderTextExtractor.GetText(page)));
        }
        return pages;
    }
}

public sealed class PlainTextExtractor : ITextExtractor
{
    public bool Handles(string contentType) => contentType is "text/plain" or "text/markdown";

    public async Task<IReadOnlyList<string>> ExtractAsync(Stream content, CancellationToken ct)
    {
        using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return [Extractors.Clean(await reader.ReadToEndAsync(ct))];
    }
}
