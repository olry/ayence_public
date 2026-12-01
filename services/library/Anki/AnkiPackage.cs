using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ayence.Library.Validation;
using Microsoft.Data.Sqlite;

namespace Ayence.Library.Anki;

public static partial class AnkiPackage
{
    public sealed record Parsed(TopicDraft[] Topics, ItemDraft[] Items);

    private sealed record Model(bool Cloze, string[] Fields, Template[] Templates);
    private sealed record Template(int Ord, string Qfmt, string Afmt);

    private const char FieldSep = '\u001f';

    public const long MaxCollectionBytes = 256L * 1024 * 1024;
    public const int MaxNotes = 50_000;

    public static Parsed Parse(Stream apkg)
    {
        using var zip = new ZipArchive(apkg, ZipArchiveMode.Read, leaveOpen: true);
        var entry = zip.GetEntry("collection.anki21b") ?? zip.GetEntry("collection.anki21") ?? zip.GetEntry("collection.anki2")
            ?? throw new InvalidDataException("Not an Anki package: no collection inside.");

        return WithTempFile(path =>
        {
            using (var file = File.Create(path))
            using (var raw = entry.Open())
            using (var collection = entry.Name.EndsWith('b') ? new ZstdSharp.DecompressionStream(raw) : raw)
                CopyBounded(collection, file);
            return Read(path);
        });
    }

    internal static T WithTempFile<T>(Func<string, T> use)
    {
        var path = Path.Combine(Path.GetTempPath(), $"ayence-anki-{Guid.NewGuid():N}.sqlite");
        try { return use(path); }
        finally { try { File.Delete(path); } catch { } }
    }

    private static void CopyBounded(Stream from, Stream to)
    {
        var buffer = new byte[1 << 16];
        long total = 0;
        int n;
        while ((n = from.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += n;
            if (total > MaxCollectionBytes) throw new InvalidDataException($"The collection inside is larger than {MaxCollectionBytes / (1024 * 1024)} MB, which is more than an import can take.");
            to.Write(buffer, 0, n);
        }
    }

    private static Parsed Read(string path)
    {
        using var conn = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        conn.Open();

        var (modelsJson, decksJson) = ReadCol(conn);
        var models = ParseModels(modelsJson);
        var decks = ParseDecks(decksJson, conn);

        var notes = new Dictionary<long, (long Mid, string Guid, string[] Fields, string[] Tags)>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "select id, guid, mid, flds, tags from notes";
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                if (notes.Count >= MaxNotes) throw new InvalidDataException($"The package has more than {MaxNotes:N0} notes, which is more than an import can take.");
                notes[r.GetInt64(0)] = (r.GetInt64(2), r.GetString(1), r.GetString(3).Split(FieldSep), r.GetString(4).Split(' ', StringSplitOptions.RemoveEmptyEntries));
            }
        }

        var cards = new List<(long Nid, string Deck, int Ord)>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "select nid, did, ord from cards order by id";
            using var r = cmd.ExecuteReader();
            while (r.Read()) cards.Add((r.GetInt64(0), decks.GetValueOrDefault(r.GetInt64(1)) ?? "Default", r.GetInt32(2)));
        }

        var parent = SharedParent(cards.Select(c => c.Deck).Distinct().ToList());
        var topics = new Dictionary<string, TopicDraft>();
        var items = new List<ItemDraft>();
        foreach (var (nid, deckName, ord) in cards)
        {
            if (!notes.TryGetValue(nid, out var note) || !models.TryGetValue(note.Mid, out var model)) continue;
            var topicName = parent is null ? deckName : deckName[(parent.Length + 2)..];
            var slug = TopicSlug(topicName);
            if (!topics.ContainsKey(slug)) topics[slug] = new TopicDraft(slug, topicName.Replace("::", " / "), null, topics.Count + 1);
            var key = $"anki-{ShortHash(note.Guid)}-{ord}";
            var source = $"Anki deck \"{deckName}\"";
            var item = model.Cloze ? ClozeItem(key, slug, source, note.Fields, ord, note.Tags) : CardItem(key, slug, source, model, note.Fields, ord, note.Tags);
            if (item is not null) items.Add(item);
        }
        return new Parsed(topics.Values.OrderBy(t => t.Order).ToArray(), items.ToArray());
    }

    private static (string models, string decks) ReadCol(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "select models, decks from col limit 1";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) throw new InvalidDataException("The Anki collection has no col row.");
        return (r.IsDBNull(0) ? "{}" : r.GetString(0), r.IsDBNull(1) ? "{}" : r.GetString(1));
    }

    private static Dictionary<long, Model> ParseModels(string json)
    {
        var result = new Dictionary<long, Model>();
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        foreach (var m in doc.RootElement.EnumerateObject())
        {
            var v = m.Value;
            var id = v.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.Number ? idEl.GetInt64() : long.Parse(m.Name);
            var fields = v.TryGetProperty("flds", out var flds) ? flds.EnumerateArray().OrderBy(f => f.GetProperty("ord").GetInt32()).Select(f => f.GetProperty("name").GetString() ?? "").ToArray() : [];
            var tmpls = v.TryGetProperty("tmpls", out var ts) ? ts.EnumerateArray().Select(t => new Template(t.GetProperty("ord").GetInt32(), t.GetProperty("qfmt").GetString() ?? "", t.GetProperty("afmt").GetString() ?? "")).OrderBy(t => t.Ord).ToArray() : [];
            var cloze = v.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.Number && type.GetInt32() == 1;
            result[id] = new Model(cloze, fields, tmpls);
        }
        return result;
    }

    private static Dictionary<long, string> ParseDecks(string json, SqliteConnection conn)
    {
        var result = new Dictionary<long, string>();
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
            foreach (var d in doc.RootElement.EnumerateObject())
                if (d.Value.TryGetProperty("name", out var name)) result[long.Parse(d.Name)] = name.GetString() ?? "Default";
        }
        catch (JsonException) { }
        if (result.Count == 0)
        {
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "select id, name from decks";
                using var r = cmd.ExecuteReader();
                while (r.Read()) result[r.GetInt64(0)] = r.GetString(1).Replace("\u001f", "::");
            }
            catch (SqliteException) { }
        }
        return result;
    }

    private static ItemDraft? CardItem(string key, string slug, string source, Model model, string[] fields, int ord, string[] tags)
    {
        var tmpl = model.Templates.FirstOrDefault(t => t.Ord == ord) ?? model.Templates.FirstOrDefault();
        var front = tmpl is null ? [0] : FieldsIn(tmpl.Qfmt, model.Fields);
        var back = tmpl is null ? Enumerable.Range(1, Math.Max(0, fields.Length - 1)).ToArray() : FieldsIn(tmpl.Afmt, model.Fields).Except(front).ToArray();
        if (front.Length == 0) front = [0];
        if (back.Length == 0) back = Enumerable.Range(0, fields.Length).Except(front).ToArray();
        var frontText = Join(fields, front);
        var backText = Join(fields, back);
        if (string.IsNullOrWhiteSpace(frontText) || string.IsNullOrWhiteSpace(backText)) return null;
        return Draft(key, "card", slug, source, tags) with { Front = frontText, Back = backText };
    }

    private static ItemDraft? ClozeItem(string key, string slug, string source, string[] fields, int ord, string[] tags)
    {
        var text = Clean(fields.Length > 0 ? fields[0] : "");
        var n = ord + 1;
        if (!ClozeMarker().IsMatch(text)) return null;
        var converted = ClozeMarker().Replace(text, m => int.Parse(m.Groups["n"].Value) == n ? "{{" + m.Groups["a"].Value + "}}" : m.Groups["a"].Value);
        if (!converted.Contains("{{")) return null;
        var extra = fields.Length > 1 ? Clean(fields[1]) : "";
        return Draft(key, "cloze", slug, source, tags) with { Text = converted, Extra = string.IsNullOrWhiteSpace(extra) ? null : extra };
    }

    private static ItemDraft Draft(string key, string type, string slug, string source, string[] tags) =>
        new(key, type, slug, source, false, tags.Length == 0 ? null : tags,
            null, null, null, null, null, null, null, null, null, null, null, null, null);

    private static int[] FieldsIn(string format, string[] fieldNames)
    {
        var found = new List<int>();
        foreach (Match m in FieldRef().Matches(format))
        {
            var name = m.Groups["name"].Value;
            var idx = Array.IndexOf(fieldNames, name);
            if (idx >= 0 && !found.Contains(idx)) found.Add(idx);
        }
        return found.ToArray();
    }

    private static string Join(string[] fields, int[] idx) =>
        string.Join("\n", idx.Where(i => i < fields.Length).Select(i => Clean(fields[i])).Where(s => s.Length > 0));

    public static string Clean(string html)
    {
        var s = html.Replace("\r", "");
        s = LineBreak().Replace(s, "\n");
        s = Sound().Replace(s, "");
        s = Tag().Replace(s, "");
        s = WebUtility.HtmlDecode(s).Replace(' ', ' ');
        s = Blank().Replace(s, "\n");
        return s.Trim();
    }

    internal static string? SharedParent(IReadOnlyList<string> deckNames)
    {
        if (deckNames.Count == 0 || deckNames.Any(d => !d.Contains("::"))) return null;
        var first = deckNames[0][..deckNames[0].IndexOf("::", StringComparison.Ordinal)];
        return deckNames.All(d => d.StartsWith(first + "::", StringComparison.Ordinal) && d.Length > first.Length + 2) ? first : null;
    }

    private static string TopicSlug(string deck)
    {
        var slug = Slug().Replace(deck.ToLowerInvariant(), "-").Trim('-');
        return "anki-" + (slug.Length == 0 ? "default" : slug);
    }

    private static string ShortHash(string s) => Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(s)))[..12].ToLowerInvariant();

    [GeneratedRegex(@"\{\{c(?<n>\d+)::(?<a>.*?)(::(?<h>.*?))?\}\}", RegexOptions.Singleline)]
    private static partial Regex ClozeMarker();
    [GeneratedRegex(@"\{\{(?![#^/])(?:[a-zA-Z0-9_-]+:)*(?<name>[^}:]+)\}\}")]
    private static partial Regex FieldRef();
    [GeneratedRegex(@"<\s*(br|/p|/div|/li|/tr)\s*/?\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreak();
    [GeneratedRegex(@"\[sound:[^\]]*\]")]
    private static partial Regex Sound();
    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();
    [GeneratedRegex(@"[ \t]*\n[ \t\n]*")]
    private static partial Regex Blank();
    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex Slug();
}
