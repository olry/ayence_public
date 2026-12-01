using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Ayence.Mcp.Api;

[McpServerToolType]
public static class Tools
{
    [McpServerTool(Name = "list_courses", ReadOnly = true, Idempotent = true), Description("The student's courses: id, name, code, next exam day, how many topics and items each has.")]
    public static Task<CallToolResult> ListCourses(Upstream up, CancellationToken ct) => Run(up, ct, async me =>
    {
        var courses = await up.Get("library", "/v1/courses", me, ct);
        return Project(courses, c => new
        {
            id = c.GetProperty("id").GetGuid(), name = c.GetProperty("name").GetString(), code = c.GetProperty("code").GetString(),
            examOn = c.GetProperty("examOn").GetString(),
            topics = c.GetProperty("topicCount").GetInt32(), items = c.GetProperty("itemCount").GetInt32(), language = c.GetProperty("language").GetString(),
        });
    });

    [McpServerTool(Name = "list_topics", ReadOnly = true, Idempotent = true), Description("The topics of one course with their slug (the 'topic' value an item must name), name, blurb and item count.")]
    public static Task<CallToolResult> ListTopics(Upstream up,
        [Description("Course id from list_courses.")] Guid courseId, CancellationToken ct) => Run(up, ct, async me =>
    {
        var topics = await up.Get("library", $"/v1/courses/{courseId}/topics", me, ct);
        return Project(topics, t => new { slug = t.GetProperty("slug").GetString(), name = t.GetProperty("name").GetString(), blurb = t.GetProperty("blurb").GetString(), items = t.GetProperty("itemCount").GetInt32() });
    });

    [McpServerTool(Name = "add_topics", Idempotent = true), Description("Create or rename topics in a course. Each topic needs a stable slug (short, lowercase, e.g. 'abg') and a name. Existing slugs are updated, new ones added.")]
    public static Task<CallToolResult> AddTopics(Upstream up,
        [Description("Course id.")] Guid courseId,
        [Description("Topics as [{\"id\": \"abg\", \"name\": \"ABG interpretation\", \"blurb\": \"optional\", \"order\": 1}].")] JsonElement topics, CancellationToken ct) => Run(up, ct, async me =>
    {
        if (topics.ValueKind != JsonValueKind.Array) throw new ArgumentException("topics must be a JSON array.");
        return await up.Put("library", $"/v1/courses/{courseId}/topics", topics, me, ct);
    });

    [McpServerTool(Name = "list_materials", ReadOnly = true, Idempotent = true), Description("The files uploaded to a course: id, file name, page count and its status ('extracted' means the text is ready to read).")]
    public static Task<CallToolResult> ListMaterials(Upstream up,
        [Description("Course id.")] Guid courseId, CancellationToken ct) => Run(up, ct, async me =>
    {
        var files = await up.Get("material", $"/v1/courses/{courseId}/files", me, ct);
        return Project(files, f => new { id = f.GetProperty("id").GetGuid(), fileName = f.GetProperty("fileName").GetString(), pages = f.GetProperty("pageCount").GetInt32(), status = f.GetProperty("status").GetString() });
    });

    [McpServerTool(Name = "read_material", ReadOnly = true, Idempotent = true), Description("The extracted text of an uploaded file, page by page. Read a window of pages at a time and cite 'file name p.N' as the source of every item you write from it.")]
    public static Task<CallToolResult> ReadMaterial(Upstream up,
        [Description("File id from list_materials.")] Guid fileId,
        [Description("First page to return, 1-based. Default 1.")] int? fromPage = null,
        [Description("Last page to return. Default: fromPage + 9, at most 30 pages a call.")] int? toPage = null, CancellationToken ct = default) => Run(up, ct, async me =>
    {
        var file = await up.Get("material", $"/v1/files/{fileId}", me, ct);
        var pages = await up.Get("material", $"/v1/files/{fileId}/pages", me, ct);
        var from = Math.Max(1, fromPage ?? 1);
        var to = Math.Min(toPage ?? from + 9, from + 29);
        var name = file.GetProperty("fileName").GetString();
        var slice = pages.EnumerateArray().Where(p => p.GetProperty("number").GetInt32() >= from && p.GetProperty("number").GetInt32() <= to)
            .Select(p => new { page = p.GetProperty("number").GetInt32(), source = $"{name} p.{p.GetProperty("number").GetInt32()}", text = p.GetProperty("text").GetString() }).ToList();
        return ToElement(new { fileName = name, pageCount = file.GetProperty("pageCount").GetInt32(), status = file.GetProperty("status").GetString(), from, to, pages = slice });
    });

    [McpServerTool(Name = "search_material", ReadOnly = true, Idempotent = true), Description("Full-text search over everything uploaded to a course: which file and page mentions the query, with a snippet.")]
    public static Task<CallToolResult> SearchMaterial(Upstream up,
        [Description("Course id.")] Guid courseId, [Description("Words to look for.")] string query, [Description("How many hits, up to 50. Default 10.")] int? limit = null, CancellationToken ct = default) => Run(up, ct, me =>
        up.Get("library", $"/v1/courses/{courseId}/search?q={Uri.EscapeDataString(query)}&limit={Math.Clamp(limit ?? 10, 1, 50)}", me, ct));

    [McpServerTool(Name = "add_items", Idempotent = true), Description("Add study items to a course. The server validates every item and saves all or none; a rejection names the item and what is missing. Every mcq option needs a rationale; every item needs a 'source' naming the file and page it came from; set \"verify\": true on anything not traceable to the material. Shapes: card {front, back, extra?}; cloze {text with {{blanks}}}; mcq {stem, options:[{text, correct, rationale}], selectAll?, teaching?}; case {scenario, vitals?, steps:[{prompt, options?, answer, rationale?}]}; recall {prompt, keyPoints:[...]}. Every item also has id (stable, unique in the course), type, topic (a slug from list_topics), tags?.")]
    public static Task<CallToolResult> AddItems(Upstream up,
        [Description("Course id.")] Guid courseId, [Description("The items, as a JSON array.")] JsonElement items, CancellationToken ct) => Run(up, ct, async me =>
    {
        if (items.ValueKind != JsonValueKind.Array) throw new ArgumentException("items must be a JSON array.");
        try
        {
            return await up.Post("library", $"/v1/courses/{courseId}/items", items, me, ct);
        }
        catch (UpstreamException ex) when (ex.Status == 400)
        {
            return JsonDocument.Parse(ex.Body).RootElement.Clone();
        }
    });

    [McpServerTool(Name = "get_due_queue", ReadOnly = true), Description("What the student should review now: items due or new, interleaved across topics, with the chance of recall for each. Never shows the answer.")]
    public static Task<CallToolResult> GetDueQueue(Upstream up,
        [Description("Course id; omit for every course.")] Guid? courseId = null, [Description("How many, default 20.")] int? limit = null, CancellationToken ct = default) => Run(up, ct, async me =>
    {
        var q = $"/v1/queue?limit={Math.Clamp(limit ?? 20, 1, 200)}" + (courseId is null ? "" : $"&course={courseId}");
        return await up.Get("learning", q, me, ct);
    });

    [McpServerTool(Name = "get_item", ReadOnly = true, Idempotent = true), Description("One item in full, answers and rationales included, to quiz the student or check a fact.")]
    public static Task<CallToolResult> GetItem(Upstream up, [Description("Item id.")] Guid itemId, CancellationToken ct) => Run(up, ct, me =>
        up.Get("library", $"/v1/items/{itemId}", me, ct));

    [McpServerTool(Name = "record_review"), Description("Record how a review went so the scheduler picks the next date: grade 1 Again, 2 Hard, 3 Good, 4 Easy. Pass correct for a marked answer and elapsedMs for the time it took.")]
    public static Task<CallToolResult> RecordReview(Upstream up,
        [Description("Item id.")] Guid itemId, [Description("1 Again, 2 Hard, 3 Good, 4 Easy.")] int grade,
        [Description("Whether a marked answer was right; omit for a self-graded card.")] bool? correct = null,
        [Description("Milliseconds the item took; omit if unknown.")] int? elapsedMs = null, CancellationToken ct = default) => Run(up, ct, me =>
        up.Post("learning", "/v1/reviews", new { itemId, grade, correct, elapsedMs }, me, ct));

    [McpServerTool(Name = "get_weak_topics", ReadOnly = true), Description("Topics ordered by mastery, weakest first, with items due and when each was last reviewed.")]
    public static Task<CallToolResult> GetWeakTopics(Upstream up,
        [Description("Course id; omit for every course.")] Guid? courseId = null, CancellationToken ct = default) => Run(up, ct, async me =>
    {
        var mastery = await up.Get("learning", "/v1/mastery" + (courseId is null ? "" : $"?course={courseId}"), me, ct);
        var topics = await up.Get("library", "/v1/topics", me, ct);
        var names = topics.EnumerateArray().ToDictionary(t => t.GetProperty("id").GetGuid(), t => t.GetProperty("name").GetString());
        return Project(mastery, m => new
        {
            topicId = m.GetProperty("topicId").GetGuid(), name = names.GetValueOrDefault(m.GetProperty("topicId").GetGuid()),
            mastery = Math.Round(m.GetProperty("mastery").GetDouble(), 3), items = m.GetProperty("itemCount").GetInt32(),
            due = m.GetProperty("dueCount").GetInt32(), lastReviewedAt = m.GetProperty("lastReviewedAt").GetString(),
        });
    });

    private static JsonElement Project<T>(JsonElement array, Func<JsonElement, T> map) => ToElement(array.EnumerateArray().Select(map).ToList());
    private static JsonElement ToElement(object value) => JsonSerializer.SerializeToElement(value, Upstream.Json);

    private static async Task<CallToolResult> Run(Upstream up, CancellationToken ct, Func<Guid, Task<JsonElement>> body)
    {
        try
        {
            var value = await body(await up.CallerAsync(ct));
            return new CallToolResult { Content = [new TextContentBlock { Text = value.ValueKind == JsonValueKind.Undefined ? "{}" : value.GetRawText() }] };
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or UpstreamException or ArgumentException)
        {
            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = ex.Message }] };
        }
    }
}
