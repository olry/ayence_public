using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Ayence.Gateway;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using Yarp.ReverseProxy.Configuration;

namespace Ayence.Tests;

public sealed class GatewayTests
{
    [Fact]
    public async Task Redis_window_limiter_admits_the_limit_then_refuses_with_a_retry_after()
    {
        var redis = await TestDb.Redis();
        using var limiter = new RedisWindowLimiter(redis, $"rl:test:{Guid.NewGuid():N}", limit: 3, TimeSpan.FromMinutes(1), NullLogger.Instance);

        for (var i = 0; i < 3; i++) Assert.True((await limiter.AcquireAsync()).IsAcquired);
        var refused = await limiter.AcquireAsync();
        Assert.False(refused.IsAcquired);
        Assert.True(refused.TryGetMetadata(MetadataName.RetryAfter, out var after));
        Assert.True(after > TimeSpan.Zero && after <= TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Without_Redis_a_limiter_fails_open_or_closed_as_told()
    {
        using var dead = await ConnectionMultiplexer.ConnectAsync("localhost:1,abortConnect=false,connectTimeout=300,syncTimeout=300");
        using var open = new RedisWindowLimiter(dead, "rl:test:open", limit: 1, TimeSpan.FromMinutes(1), NullLogger.Instance);
        Assert.False(open.AttemptAcquire().IsAcquired);
        Assert.True((await open.AcquireAsync()).IsAcquired);

        using var closed = new RedisWindowLimiter(dead, "rl:test:closed", limit: 1, TimeSpan.FromMinutes(1), NullLogger.Instance, failOpen: false);
        var refused = await closed.AcquireAsync();
        Assert.False(refused.IsAcquired);
        Assert.True(refused.TryGetMetadata(RedisWindowLimiter.Unavailable, out var down) && down);
        Assert.True(refused.TryGetMetadata(MetadataName.RetryAfter, out var after) && after > TimeSpan.Zero);
    }

    private static WebApplicationFactory<Gateway.Marker> Gateway(params (string key, string value)[] settings) =>
        new WebApplicationFactory<Gateway.Marker>().WithWebHostBuilder(b => { foreach (var (key, value) in settings) b.UseSetting(key, value); });

    [Fact]
    public async Task The_assistant_switch_removes_the_mcp_route_and_cluster()
    {
        using (var on = Gateway())
        {
            var config = on.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            Assert.Contains(config.Clusters, c => c.ClusterId == "mcp");
            Assert.Contains(config.Routes, r => r.ClusterId == "mcp");
            Assert.Equal(HttpStatusCode.Unauthorized, (await on.CreateDefaultClient().GetAsync("/api/mcp/anything")).StatusCode);
        }
        using (var off = Gateway(("Features:Assistant", "false")))
        {
            var config = off.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            Assert.DoesNotContain(config.Clusters, c => c.ClusterId == "mcp");
            Assert.DoesNotContain(config.Routes, r => r.ClusterId == "mcp");
            Assert.Equal(4, config.Clusters.Count);
            Assert.Equal(HttpStatusCode.NotFound, (await off.CreateDefaultClient().GetAsync("/api/mcp/anything")).StatusCode);
        }
    }

    [Fact]
    public async Task Service_health_is_not_for_anonymous_callers()
    {
        using var gateway = Gateway();
        Assert.Equal(HttpStatusCode.Unauthorized, (await gateway.CreateDefaultClient().GetAsync("/health/services")).StatusCode);
    }

    private static DefaultHttpContext Request(string method, string key)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.Path = "/api/learning/v1/reviews";
        ctx.Request.Headers[Idempotency.Header] = key;
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", $"user-{key}")], "test"));
        ctx.Response.Body = new MemoryStream();
        return ctx;
    }

    private static string Body(HttpContext ctx) => Encoding.UTF8.GetString(((MemoryStream)ctx.Response.Body).ToArray());

    [Fact]
    public async Task A_repeated_idempotency_key_replays_the_first_response_without_running_again()
    {
        var redis = await TestDb.Redis();
        var calls = 0;
        var middleware = new Idempotency(async ctx =>
        {
            calls++;
            ctx.Response.StatusCode = 201;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsync(JsonSerializer.Serialize(new { call = calls }));
        }, redis, NullLogger<Idempotency>.Instance);
        var key = Guid.NewGuid().ToString("N");

        var first = Request("POST", key);
        await middleware.InvokeAsync(first);
        Assert.Equal(201, first.Response.StatusCode);
        Assert.Equal("""{"call":1}""", Body(first));

        var second = Request("POST", key);
        await middleware.InvokeAsync(second);
        Assert.Equal(1, calls);
        Assert.Equal(201, second.Response.StatusCode);
        Assert.Equal("application/json", second.Response.ContentType);
        Assert.Equal("true", second.Response.Headers["Idempotent-Replayed"]);
        Assert.Equal("""{"call":1}""", Body(second));

        var other = Request("POST", Guid.NewGuid().ToString("N"));
        await middleware.InvokeAsync(other);
        Assert.Equal(2, calls);

        var get = Request("GET", key);
        await middleware.InvokeAsync(get);
        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task A_malformed_idempotency_key_is_refused()
    {
        var middleware = new Idempotency(_ => Task.CompletedTask, await TestDb.Redis(), NullLogger<Idempotency>.Instance);
        var ctx = Request("POST", "not valid!");
        await middleware.InvokeAsync(ctx);
        Assert.Equal(400, ctx.Response.StatusCode);
    }
}
