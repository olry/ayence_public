using System.Text;
using System.Text.Json;
using StackExchange.Redis;

namespace Ayence.Gateway;

public sealed class Idempotency(RequestDelegate next, IConnectionMultiplexer redis, ILogger<Idempotency> log)
{
    public const string Header = "Idempotency-Key";
    private const int MaxBody = 256 * 1024;
    private static readonly TimeSpan Keep = TimeSpan.FromHours(24), Pending = TimeSpan.FromSeconds(60);

    private sealed record Stored(int S, string? T, string B);

    public async Task InvokeAsync(HttpContext ctx)
    {
        var key = ctx.Request.Headers[Header].FirstOrDefault();
        var sub = ctx.User.FindFirst("sub")?.Value;
        if (key is null || sub is null || !HttpMethods.IsPost(ctx.Request.Method) && !HttpMethods.IsPut(ctx.Request.Method) && !HttpMethods.IsPatch(ctx.Request.Method))
        {
            await next(ctx);
            return;
        }
        if (key.Length is 0 or > 128 || key.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or ':' or '.')))
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ctx.Response.WriteAsJsonAsync(new { message = "Idempotency-Key must be 1 to 128 characters of letters, digits, '-', '_', ':' or '.'." });
            return;
        }

        var redisKey = (RedisKey)$"idem:{sub}:{ctx.Request.Method}:{ctx.Request.Path}:{key}";
        IDatabase db;
        try
        {
            db = redis.GetDatabase();
            if (!await db.StringSetAsync(redisKey, "pending", Pending, When.NotExists))
            {
                var existing = await db.StringGetAsync(redisKey);
                if (existing == "pending")
                {
                    ctx.Response.StatusCode = StatusCodes.Status409Conflict;
                    await ctx.Response.WriteAsJsonAsync(new { message = "A request with this Idempotency-Key is still in progress." });
                    return;
                }
                if (existing.HasValue && JsonSerializer.Deserialize<Stored>((string)existing!) is { } stored)
                {
                    ctx.Response.StatusCode = stored.S;
                    ctx.Response.Headers["Idempotent-Replayed"] = "true";
                    if (stored.T is not null) ctx.Response.ContentType = stored.T;
                    await ctx.Response.Body.WriteAsync(Convert.FromBase64String(stored.B), ctx.RequestAborted);
                    return;
                }
            }
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            log.LogWarning(ex, "idempotency store unreachable; passing the request through");
            await next(ctx);
            return;
        }

        var original = ctx.Response.Body;
        using var buffer = new MemoryStream();
        ctx.Response.Body = buffer;
        try
        {
            await next(ctx);
            buffer.Position = 0;
            await buffer.CopyToAsync(original, ctx.RequestAborted);
        }
        finally
        {
            ctx.Response.Body = original;
        }

        try
        {
            if (buffer.Length <= MaxBody && ctx.Response.StatusCode < 500)
                await db.StringSetAsync(redisKey, JsonSerializer.Serialize(new Stored(ctx.Response.StatusCode, ctx.Response.ContentType, Convert.ToBase64String(buffer.ToArray()))), Keep);
            else
                await db.KeyDeleteAsync(redisKey);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            log.LogWarning(ex, "idempotency store unreachable after the request");
        }
    }
}
