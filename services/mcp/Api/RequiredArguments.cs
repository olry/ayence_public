using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Ayence.Mcp.Api;

public static class RequiredArguments
{
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Tools(McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (ctx, ct) =>
        {
            if (ctx.MatchedPrimitive is McpServerTool tool)
            {
                var missing = Missing(tool.ProtocolTool.InputSchema, ctx.Params?.Arguments?.Keys);
                if (missing.Count > 0)
                    return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = Message(tool.ProtocolTool.Name, missing) }] };
            }
            return await next(ctx, ct);
        };

    public static McpRequestHandler<GetPromptRequestParams, GetPromptResult> Prompts(McpRequestHandler<GetPromptRequestParams, GetPromptResult> next) =>
        async (ctx, ct) =>
        {
            if (ctx.MatchedPrimitive is McpServerPrompt prompt)
            {
                var given = ctx.Params?.Arguments?.Keys;
                var missing = (prompt.ProtocolPrompt.Arguments ?? [])
                    .Where(a => a.Required == true && !(given?.Contains(a.Name) ?? false))
                    .Select(a => a.Name).ToList();
                if (missing.Count > 0) throw new McpProtocolException(Message(prompt.ProtocolPrompt.Name, missing), McpErrorCode.InvalidParams);
            }
            return await next(ctx, ct);
        };

    internal static List<string> Missing(JsonElement schema, IEnumerable<string>? given)
    {
        if (schema.ValueKind != JsonValueKind.Object || !schema.TryGetProperty("required", out var required) || required.ValueKind != JsonValueKind.Array) return [];
        var have = given?.ToHashSet() ?? [];
        return required.EnumerateArray().Select(r => r.GetString()).OfType<string>().Where(name => !have.Contains(name)).ToList();
    }

    private static string Message(string name, List<string> missing) =>
        $"{name} needs {string.Join(" and ", missing.Select(m => $"'{m}'"))}. Call it again with {(missing.Count == 1 ? "that argument" : "those arguments")}.";
}
