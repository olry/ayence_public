using Ayence.Mcp.Api;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults("mcp");

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<Upstream>();
builder.Services.AddSingleton<Connections>();
foreach (var (name, port) in new[] { ("Library", 5101), ("Learning", 5102), ("Material", 5104), ("Identity", 5103) })
    builder.Services.AddHttpClient(name.ToLowerInvariant(), c => c.BaseAddress = builder.Configuration.ServiceAddress(name, port));

var brand = builder.Configuration["App:Name"] is { Length: > 0 } named ? named : "Ayence";
builder.Services.AddMcpServer(o =>
    {
        o.ServerInfo = new() { Name = brand, Version = "1.0.0" };
        o.ServerInstructions = $"{brand} holds the student's courses, uploaded material, study items and review schedule. " +
            "Read material with read_material, write items with add_items (validated server-side: sources and rationales required), " +
            "and run reviews with get_due_queue, get_item and record_review. The generate_from_material prompt carries the full spec.";
    })
    .WithHttpTransport(o => o.Stateless = true)
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly()
    .WithRequestFilters(f => f.AddCallToolFilter(RequiredArguments.Tools).AddGetPromptFilter(RequiredArguments.Prompts));

var app = builder.Build();
app.UseServiceDefaults();

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/v1/mcp"))
    {
        try { await ctx.RequestServices.GetRequiredService<Connections>().ResolveAsync(ctx, ctx.RequestAborted); }
        catch (UnauthorizedAccessException ex)
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(new { message = ex.Message });
            return;
        }
    }
    await next();
});

app.MapGet("/v1/manifest", () => Results.Ok(new
{
    protocol = "mcp",
    transport = "streamable-http",
    endpoint = "/api/mcp/v1/mcp",
    auth = "Bearer <connection token from Settings>",
    tools = new[] { "list_courses", "list_topics", "add_topics", "list_materials", "read_material", "search_material", "add_items", "get_due_queue", "get_item", "record_review", "get_weak_topics" },
    prompts = new[] { "generate_from_material", "quiz_me" },
}));

app.MapMcp("/v1/mcp");

app.Run();

public partial class Program { }
