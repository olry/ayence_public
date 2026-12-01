using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Ayence.Material.Extraction;

public sealed class OfficeExtractor : ITextExtractor
{
    public const string Docx = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
    public const string Pptx = "application/vnd.openxmlformats-officedocument.presentationml.presentation";

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private const int ChunkChars = 3000;

    public bool Handles(string contentType) => contentType is Docx or Pptx;

    public async Task<IReadOnlyList<string>> ExtractAsync(Stream content, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        ms.Position = 0;
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
        var slides = zip.Entries.Where(e => Regex.IsMatch(e.FullName, @"^ppt/slides/slide\d+\.xml$")).ToList();
        if (slides.Count > 0) return Slides(slides, ct);
        var document = zip.GetEntry("word/document.xml") ?? throw new InvalidDataException("Not a Word document: word/document.xml is missing.");
        return Pages(document, ct);
    }

    private static List<string> Slides(List<ZipArchiveEntry> entries, CancellationToken ct)
    {
        var pages = new List<string>();
        foreach (var entry in entries.OrderBy(e => int.Parse(Regex.Match(e.FullName, @"slide(\d+)\.xml").Groups[1].Value)))
        {
            ct.ThrowIfCancellationRequested();
            using var stream = entry.Open();
            var xml = XDocument.Load(stream);
            var lines = xml.Descendants(A + "p").Select(p => string.Concat(p.Descendants(A + "t").Select(t => t.Value))).Where(l => l.Length > 0);
            pages.Add(Extractors.Clean(string.Join("\n", lines)));
        }
        return pages;
    }

    private static List<string> Pages(ZipArchiveEntry entry, CancellationToken ct)
    {
        using var stream = entry.Open();
        var xml = XDocument.Load(stream);
        var pages = new List<string>();
        var current = new StringBuilder();
        foreach (var p in xml.Descendants(W + "p"))
        {
            ct.ThrowIfCancellationRequested();
            var breaks = p.Descendants(W + "lastRenderedPageBreak").Any() || p.Descendants(W + "br").Any(b => (string?)b.Attribute(W + "type") == "page");
            if (breaks && current.Length > 0) { pages.Add(Extractors.Clean(current.ToString())); current.Clear(); }
            var text = string.Concat(p.Descendants().Where(n => n.Name == W + "t" || n.Name == W + "tab").Select(n => n.Name == W + "tab" ? "\t" : n.Value));
            if (text.Length > 0) current.Append(text).Append('\n');
        }
        if (current.Length > 0) pages.Add(Extractors.Clean(current.ToString()));
        if (pages.Count == 1 && pages[0].Length > ChunkChars * 1.5) pages = Chunk(pages[0]);
        return pages;
    }

    private static List<string> Chunk(string text)
    {
        var pages = new List<string>();
        var current = new StringBuilder();
        foreach (var paragraph in text.Split('\n'))
        {
            if (current.Length > 0 && current.Length + paragraph.Length > ChunkChars) { pages.Add(current.ToString().Trim()); current.Clear(); }
            current.Append(paragraph).Append('\n');
        }
        if (current.Length > 0) pages.Add(current.ToString().Trim());
        return pages;
    }
}
