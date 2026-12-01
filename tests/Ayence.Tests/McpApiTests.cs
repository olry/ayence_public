using System.Net.Http.Headers;
using System.Text;

namespace Ayence.Tests;

public sealed class McpApiTests : IDisposable
{
    private static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Connection = Guid.Parse("cccccccc-1111-1111-1111-111111111111");
    private static readonly Guid Course = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private readonly FakeUpstream _upstream = new();
    private readonly WebApplicationFactory<Mcp.Marker> _factory;

    public McpApiTests()
    {
        _factory = new WebApplicationFactory<Mcp.Marker>().WithWebHostBuilder(b =>
            b.ConfigureServices(s => s.ConfigureHttpClientDefaults(h => h.ConfigurePrimaryHttpMessageHandler(() => _upstream))));
    }

    private sealed class FakeUpstream : HttpMessageHandler
    {
        public List<(string Method, string Path, string? User, string? Body)> Calls { get; } = [];
        public bool ConnectionActive { get; set; } = true;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.PathAndQuery;
            var user = request.Headers.TryGetValues("X-User-Id", out var v) ? v.First() : null;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            Calls.Add((request.Method.Method, path, user, body));
            object? answer = null;
            var status = HttpStatusCode.OK;
            if (path.StartsWith("/v1/connections/")) status = ConnectionActive ? HttpStatusCode.NoContent : HttpStatusCode.Gone;
            else if (path == "/v1/courses") answer = new[] { new { id = Course, name = "Respiratory", code = "NURS 241", examOn = "2026-10-18", topicCount = 2, itemCount = 5, language = "en" } };
            else if (path == $"/v1/courses/{Course}/items" && request.Method == HttpMethod.Post)
            {
                status = HttpStatusCode.BadRequest;
                answer = new { message = "Some items failed validation. Nothing was saved.", rejected = new[] { new { index = 0, id = "x1", errors = new[] { "option 2 needs a rationale" } } } };
            }
            else if (path.StartsWith("/v1/queue")) answer = new[] { new { itemId = Guid.NewGuid(), courseId = Course, topicId = Guid.NewGuid(), type = "mcq", stem = "Interpret this gas", isNew = false, due = "2026-09-01T00:00:00Z", recall = 0.42 } };
            else status = HttpStatusCode.NotFound;
            var res = new HttpResponseMessage(status);
            if (answer is not null) res.Content = JsonContent.Create(answer);
            return res;
        }
    }

    private static string Jwt(string header, string payload)
    {
        static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{B64(header)}.{B64(payload)}.sig";
    }

    private static string ConnectionToken(Guid jti) => Jwt("{\"alg\":\"RS256\"}", $"{{\"sub\":\"{User}\",\"kind\":\"mcp\",\"jti\":\"{jti}\"}}");

    private HttpClient Client(string? token = null)
    {
        var c = _factory.CreateDefaultClient();
        c.DefaultRequestHeaders.Add("X-User-Id", User.ToString());
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token ?? ConnectionToken(Connection));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        return c;
    }

    private static async Task<JsonElement> Rpc(HttpClient c, string method, object? @params = null)
    {
        var res = await c.PostAsJsonAsync("/v1/mcp", new { jsonrpc = "2.0", id = 1, method, @params = @params ?? new { } });
        var text = await res.Content.ReadAsStringAsync();
        Assert.True(res.IsSuccessStatusCode, $"{method}: {(int)res.StatusCode} {text}");
        var json = res.Content.Headers.ContentType?.MediaType == "text/event-stream"
            ? string.Join("", text.Split('\n').Where(l => l.StartsWith("data:")).Select(l => l["data:".Length..].Trim()))
            : text;
        return JsonDocument.Parse(json).RootElement;
    }

    private static string ToolText(JsonElement rpc) => rpc.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!;

    [Fact]
    public async Task Tools_are_listed_and_run_on_the_students_behalf()
    {
        var c = Client();
        var init = await Rpc(c, "initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "test", version = "1" } });
        Assert.Equal("Ayence", init.GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString());

        var tools = await Rpc(c, "tools/list");
        var names = tools.GetProperty("result").GetProperty("tools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToList();
        Assert.Contains("list_courses", names);
        Assert.Contains("add_items", names);
        Assert.Contains("record_review", names);

        var courses = await Rpc(c, "tools/call", new { name = "list_courses", arguments = new { } });
        var text = ToolText(courses);
        Assert.Contains("NURS 241", text);
        Assert.Contains("2026-10-18", text);
        Assert.Contains(_upstream.Calls, x => x.Path == $"/v1/connections/{Connection}/touch");
        Assert.Contains(_upstream.Calls, x => x.Path == "/v1/courses" && x.User == User.ToString());

        var prompts = await Rpc(c, "prompts/list");
        Assert.Contains(prompts.GetProperty("result").GetProperty("prompts").EnumerateArray(), p => p.GetProperty("name").GetString() == "generate_from_material");
    }

    [Fact]
    public async Task A_validation_rejection_comes_back_readable()
    {
        var c = Client();
        var res = await Rpc(c, "tools/call", new { name = "add_items", arguments = new { courseId = Course, items = new[] { new { id = "x1", type = "mcq", topic = "abg" } } } });
        var text = ToolText(res);
        Assert.Contains("needs a rationale", text);
        var sent = Assert.Single(_upstream.Calls, x => x.Method == "POST" && x.Path == $"/v1/courses/{Course}/items");
        Assert.Contains("\"x1\"", sent.Body);
    }

    [Fact]
    public async Task A_revoked_connection_is_refused_and_a_persons_token_is_not_a_connection()
    {
        _upstream.ConnectionActive = false;
        foreach (var (method, @params) in new (string, object)[]
        {
            ("initialize", new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "test", version = "1" } }),
            ("prompts/get", new { name = "quiz_me", arguments = new { courseId = Course.ToString() } }),
            ("tools/call", new { name = "list_courses", arguments = new { } }),
        })
        {
            var refused = await Client().PostAsJsonAsync("/v1/mcp", new { jsonrpc = "2.0", id = 1, method, @params });
            Assert.Equal(HttpStatusCode.Unauthorized, refused.StatusCode);
            Assert.Contains("revoked", await refused.Content.ReadAsStringAsync());
        }
        Assert.DoesNotContain(_upstream.Calls, x => x.Path == "/v1/courses");

        var personal = Jwt("{}", $"{{\"sub\":\"{User}\",\"jti\":\"abc\"}}");
        var notAConnection = await Client(personal).PostAsJsonAsync("/v1/mcp", new { jsonrpc = "2.0", id = 1, method = "tools/list", @params = new { } });
        Assert.Equal(HttpStatusCode.Unauthorized, notAConnection.StatusCode);
    }

    [Fact]
    public async Task A_missing_required_argument_is_named_for_the_assistant()
    {
        var tool = await Rpc(Client(), "tools/call", new { name = "read_material", arguments = new { materialId = Guid.NewGuid() } });
        Assert.True(tool.GetProperty("result").GetProperty("isError").GetBoolean());
        Assert.Contains("'fileId'", ToolText(tool));

        var prompt = await Rpc(Client(), "prompts/get", new { name = "generate_from_material", arguments = new { courseId = Course.ToString() } });
        var error = prompt.GetProperty("error");
        Assert.Equal(-32602, error.GetProperty("code").GetInt32());
        Assert.Contains("'fileId'", error.GetProperty("message").GetString());
    }

    public void Dispose() => _factory.Dispose();
}
