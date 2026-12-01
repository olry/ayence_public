using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ayence.Library.Domain;
using Microsoft.Data.Sqlite;

namespace Ayence.Library.Anki;

public static class AnkiExport
{
    private const long BasicModel = 1700000000001;
    private const long ClozeModel = 1700000000002;
    private const string FieldSep = "\u001f";

    public static byte[] Write(string brand, string courseName, IReadOnlyList<Topic> topics, IReadOnlyList<Item> items) => AnkiPackage.WithTempFile(path =>
    {
        BuildCollection(path, brand, courseName, topics, items);
        using var zipStream = new MemoryStream();
        using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using (var e = zip.CreateEntry("collection.anki2", CompressionLevel.Optimal).Open()) { using var f = File.OpenRead(path); f.CopyTo(e); }
            using (var e = zip.CreateEntry("media").Open()) { e.Write("{}"u8); }
        }
        return zipStream.ToArray();
    });

    private static void BuildCollection(string path, string brand, string courseName, IReadOnlyList<Topic> topics, IReadOnlyList<Item> items)
    {
        using var conn = new SqliteConnection($"Data Source={path};Pooling=False");
        conn.Open();
        Exec(conn, Schema);

        var now = DateTimeOffset.UtcNow;
        var ms = now.ToUnixTimeMilliseconds();
        var secs = now.ToUnixTimeSeconds();
        var decks = new Dictionary<Guid, long>();
        var deckJson = new Dictionary<string, object> { ["1"] = Deck(1, "Default", ms) };
        var i = 0;
        foreach (var t in topics.OrderBy(t => t.Order))
        {
            var did = 1700000000100 + i++;
            decks[t.Id] = did;
            deckJson[did.ToString()] = Deck(did, $"{courseName}::{t.Name.Replace("::", " ")}", ms);
        }

        var models = new Dictionary<string, object>
        {
            [BasicModel.ToString()] = Model(BasicModel, $"{brand} Basic", 0, ["Front", "Back"], [("Card 1", "{{Front}}", "{{FrontSide}}<hr id=answer>{{Back}}")], ms),
            [ClozeModel.ToString()] = Model(ClozeModel, $"{brand} Cloze", 1, ["Text", "Extra"], [("Cloze", "{{cloze:Text}}", "{{cloze:Text}}<br>{{Extra}}")], ms),
        };

        using var tx = conn.BeginTransaction();
        Insert(conn, "insert into col values (1, $crt, $mod, $scm, 11, 0, 0, 0, $conf, $models, $decks, $dconf, '{}')",
            ("$crt", secs), ("$mod", ms), ("$scm", ms),
            ("$conf", JsonSerializer.Serialize(new { nextPos = 1, estTimes = true, activeDecks = new[] { 1 }, sortType = "noteFld", timeLim = 0, sortBackwards = false, addToCur = true, curDeck = 1, newBury = true, newSpread = 0, dueCounts = true, curModel = BasicModel.ToString(), collapseTime = 1200 })),
            ("$models", JsonSerializer.Serialize(models)), ("$decks", JsonSerializer.Serialize(deckJson)), ("$dconf", DefaultDconf));

        long noteId = ms, cardId = ms, due = 0;
        foreach (var item in items.OrderBy(x => x.Key))
        {
            if (!decks.TryGetValue(item.TopicId, out var did)) continue;
            var (mid, fields, cardCount) = Fields(item);
            if (fields is null) continue;
            var sfld = Strip(fields[0]);
            var guid = Convert.ToBase64String(item.Id.ToByteArray())[..10];
            var tags = Tags(item.TagsJson);
            Insert(conn, "insert into notes values ($id, $guid, $mid, $mod, -1, $tags, $flds, $sfld, $csum, 0, '')",
                ("$id", noteId), ("$guid", guid), ("$mid", mid), ("$mod", secs), ("$tags", tags.Length == 0 ? "" : " " + string.Join(" ", tags) + " "),
                ("$flds", string.Join(FieldSep, fields)), ("$sfld", sfld), ("$csum", Checksum(sfld)));
            for (var ord = 0; ord < cardCount; ord++)
            {
                Insert(conn, "insert into cards values ($id, $nid, $did, $ord, $mod, -1, 0, 0, $due, 0, 0, 0, 0, 0, 0, 0, 0, '')",
                    ("$id", cardId++), ("$nid", noteId), ("$did", did), ("$ord", ord), ("$mod", secs), ("$due", ++due));
            }
            noteId++;
        }
        tx.Commit();
    }

    private static (long mid, string[]? fields, int cards) Fields(Item item)
    {
        using var doc = JsonDocument.Parse(item.Payload);
        var p = doc.RootElement;
        string S(string name) => Prop(p, name);
        static char Letter(int k) => "ABCDEFGH"[Math.Min(k, 7)];
        switch (item.Type)
        {
            case ItemType.Card:
                return (BasicModel, [Html(S("front")), Html(S("back") + Extra(S("extra")))], 1);
            case ItemType.Cloze:
            {
                var n = 0;
                var text = Stems.Blank().Replace(S("text"), m => $"{{{{c{++n}::{m.Groups[1].Value}}}}}");
                return n == 0 ? (0, null, 0) : (ClozeModel, [Html(text), Html(S("extra"))], n);
            }
            case ItemType.Mcq:
            {
                var options = p.TryGetProperty("options", out var o) ? o.EnumerateArray().ToList() : [];
                var front = S("stem") + "\n\n" + string.Join("\n", options.Select((x, k) => $"{Letter(k)}. {Prop(x, "text")}"));
                var correct = options.Select((x, k) => (x, k)).Where(t => t.x.TryGetProperty("correct", out var c) && c.ValueKind == JsonValueKind.True).ToList();
                var back = string.Join("\n", correct.Select(t => $"{Letter(t.k)}. {Prop(t.x, "text")}"))
                    + "\n\n" + string.Join("\n", options.Select((x, k) => $"{Letter(k)}: {Prop(x, "rationale")}"))
                    + Extra(S("teaching"));
                return (BasicModel, [Html(front), Html(back)], 1);
            }
            case ItemType.Recall:
            {
                var points = p.TryGetProperty("keyPoints", out var kp) ? kp.EnumerateArray().Select(x => "• " + x.GetString()).ToList() : [];
                return (BasicModel, [Html(S("prompt")), Html(string.Join("\n", points))], 1);
            }
            case ItemType.Case:
            {
                var steps = p.TryGetProperty("steps", out var st) ? st.EnumerateArray().ToList() : [];
                var front = S("scenario") + "\n\n" + string.Join("\n", steps.Select((x, k) => $"{k + 1}. {Prop(x, "prompt")}"));
                var back = string.Join("\n", steps.Select((x, k) => $"{k + 1}. {Prop(x, "answer")}" + (Prop(x, "rationale") is { Length: > 0 } r ? $" ({r})" : "")));
                return (BasicModel, [Html(front), Html(back)], 1);
            }
            default:
                return (0, null, 0);
        }
    }

    private static string Prop(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
    private static string Extra(string s) => string.IsNullOrWhiteSpace(s) ? "" : "\n\n" + s;
    private static string Html(string text) => System.Net.WebUtility.HtmlEncode(text).Replace("\n", "<br>");
    private static string Strip(string html) => Regex.Replace(html, "<[^>]+>", "").Trim();
    private static long Checksum(string s) => long.Parse(Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(s)))[..8], System.Globalization.NumberStyles.HexNumber);
    private static string[] Tags(string json) { try { return JsonSerializer.Deserialize<string[]>(json) ?? []; } catch { return []; } }

    private static object Deck(long id, string name, long ms) => new
    {
        id, name, mod = ms / 1000, usn = -1, lrnToday = new[] { 0, 0 }, revToday = new[] { 0, 0 }, newToday = new[] { 0, 0 }, timeToday = new[] { 0, 0 },
        collapsed = false, browserCollapsed = false, desc = "", dyn = 0, conf = 1, extendNew = 10, extendRev = 50,
    };

    private static object Model(long id, string name, int type, string[] fields, (string name, string q, string a)[] templates, long ms) => new
    {
        id, name, type, mod = ms / 1000, usn = -1, sortf = 0, did = 1, latexPre = "", latexPost = "", css = ".card { font-family: arial; font-size: 20px; text-align: center; color: black; background-color: white; }",
        flds = fields.Select((f, i) => new { name = f, ord = i, sticky = false, rtl = false, font = "Arial", size = 20, media = Array.Empty<string>() }).ToArray(),
        tmpls = templates.Select((t, i) => new { name = t.name, ord = i, qfmt = t.q, afmt = t.a, bqfmt = "", bafmt = "", did = (long?)null }).ToArray(),
        req = new object[] { new object[] { 0, "any", new[] { 0 } } }, tags = Array.Empty<string>(), vers = Array.Empty<string>(),
    };

    private const string DefaultDconf = """{"1":{"id":1,"name":"Default","mod":0,"usn":0,"maxTaken":60,"autoplay":true,"timer":0,"replayq":true,"new":{"bury":true,"delays":[1,10],"initialFactor":2500,"ints":[1,4,7],"order":1,"perDay":20,"separate":true},"rev":{"bury":true,"ease4":1.3,"fuzz":0.05,"ivlFct":1,"maxIvl":36500,"minSpace":1,"perDay":200},"lapse":{"delays":[10],"leechAction":0,"leechFails":8,"minInt":1,"mult":0}}}""";

    private const string Schema = """
        create table col (id integer primary key, crt integer not null, mod integer not null, scm integer not null, ver integer not null, dty integer not null, usn integer not null, ls integer not null, conf text not null, models text not null, decks text not null, dconf text not null, tags text not null);
        create table notes (id integer primary key, guid text not null, mid integer not null, mod integer not null, usn integer not null, tags text not null, flds text not null, sfld integer not null, csum integer not null, flags integer not null, data text not null);
        create table cards (id integer primary key, nid integer not null, did integer not null, ord integer not null, mod integer not null, usn integer not null, type integer not null, queue integer not null, due integer not null, ivl integer not null, factor integer not null, reps integer not null, lapses integer not null, left integer not null, odue integer not null, odid integer not null, flags integer not null, data text not null);
        create table revlog (id integer primary key, cid integer not null, usn integer not null, ease integer not null, ivl integer not null, lastIvl integer not null, factor integer not null, time integer not null, type integer not null);
        create table graves (usn integer not null, oid integer not null, type integer not null);
        create index ix_notes_usn on notes (usn);
        create index ix_cards_usn on cards (usn);
        create index ix_revlog_usn on revlog (usn);
        create index ix_cards_nid on cards (nid);
        create index ix_cards_sched on cards (did, queue, due);
        create index ix_revlog_cid on revlog (cid);
        create index ix_notes_csum on notes (csum);
        """;

    private static void Exec(SqliteConnection conn, string sql) { using var cmd = conn.CreateCommand(); cmd.CommandText = sql; cmd.ExecuteNonQuery(); }
    private static void Insert(SqliteConnection conn, string sql, params (string name, object value)[] args)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        cmd.ExecuteNonQuery();
    }
}
