using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace Ayence.Mcp.Api;

public sealed class Upstream(IHttpClientFactory factory, IHttpContextAccessor http, Connections connections)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<Guid> CallerAsync(CancellationToken ct) =>
        connections.ResolveAsync(http.HttpContext ?? throw new InvalidOperationException("No request."), ct);

    public Task<JsonElement> Get(string service, string path, Guid user, CancellationToken ct) => Send(service, HttpMethod.Get, path, null, user, ct);
    public Task<JsonElement> Post(string service, string path, object body, Guid user, CancellationToken ct) => Send(service, HttpMethod.Post, path, body, user, ct);
    public Task<JsonElement> Put(string service, string path, object body, Guid user, CancellationToken ct) => Send(service, HttpMethod.Put, path, body, user, ct);

    private async Task<JsonElement> Send(string service, HttpMethod method, string path, object? body, Guid user, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, path).AsUser(user);
        if (body is not null) req.Content = JsonContent.Create(body, options: Json);
        using var res = await factory.CreateClient(service).SendAsync(req, ct);
        var text = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            string message;
            try { message = JsonDocument.Parse(text).RootElement.TryGetProperty("message", out var m) ? m.GetString() ?? text : text; }
            catch (JsonException) { message = text; }
            throw new UpstreamException((int)res.StatusCode, $"{service} answered {(int)res.StatusCode}: {message}", text);
        }
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }
}

public sealed class UpstreamException(int status, string message, string body) : Exception(message)
{
    public int Status { get; } = status;
    public string Body { get; } = body;
}

public sealed class Connections(IHttpClientFactory factory, IMemoryCache cache, ILogger<Connections> log)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    public async Task<Guid> ResolveAsync(HttpContext ctx, CancellationToken ct)
    {
        if (!Guid.TryParse(ctx.Request.Headers[CurrentUser.Header].FirstOrDefault(), out var user))
            throw new UnauthorizedAccessException("The request did not come through the gateway.");
        var auth = ctx.Request.Headers.Authorization.ToString();
        if (!auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) throw new UnauthorizedAccessException("A connection token is required.");
        var bearer = auth["Bearer ".Length..].Trim();
        var jti = JtiOf(bearer) ?? throw new UnauthorizedAccessException("The token is not a connection token.");

        var ok = await cache.GetOrCreateAsync($"conn:{jti}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Ttl;
            using var req = new HttpRequestMessage(HttpMethod.Post, $"/v1/connections/{jti}/touch");
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
            var ua = ctx.Request.Headers.UserAgent.ToString();
            if (ua.Length > 0) req.Headers.TryAddWithoutValidation("User-Agent", ua);
            using var res = await factory.CreateClient("identity").SendAsync(req, ct);
            if (res.StatusCode is System.Net.HttpStatusCode.NoContent) return true;
            log.LogInformation("connection {Jti} refused by Identity: {Status}", jti, (int)res.StatusCode);
            return false;
        });
        if (!ok) throw new UnauthorizedAccessException("This connection was revoked or has expired. Create a new one in Settings.");
        return user;
    }

    internal static string? JtiOf(string jwt)
    {
        var parts = jwt.Split('.');
        if (parts.Length != 3) return null;
        try
        {
            using var doc = JsonDocument.Parse(Base64UrlTextEncoder.Decode(parts[1]));
            if (!doc.RootElement.TryGetProperty("kind", out var kind) || kind.GetString() != "mcp") return null;
            return doc.RootElement.TryGetProperty("jti", out var jti) ? jti.GetString() : null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException) { return null; }
    }
}
