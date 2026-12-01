using System.Threading.RateLimiting;
using StackExchange.Redis;

namespace Ayence.Gateway;

public sealed class RedisWindowLimiter(IConnectionMultiplexer redis, string keyPrefix, int limit, TimeSpan window, ILogger log, bool failOpen = true) : RateLimiter
{
    public static readonly MetadataName<bool> Unavailable = MetadataName.Create<bool>("unavailable");
    private const string Script = """
        local c = redis.call('INCR', KEYS[1])
        if c == 1 then redis.call('PEXPIRE', KEYS[1], ARGV[1]) end
        return c
        """;
    private DateTimeOffset _lastUse = DateTimeOffset.UtcNow;

    public override TimeSpan? IdleDuration => DateTimeOffset.UtcNow - _lastUse;
    public override RateLimiterStatistics? GetStatistics() => null;

    protected override RateLimitLease AttemptAcquireCore(int permitCount) => Lease.NotYet;

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken ct)
    {
        _lastUse = DateTimeOffset.UtcNow;
        var bucket = _lastUse.ToUnixTimeMilliseconds() / (long)window.TotalMilliseconds;
        try
        {
            var count = (long)await redis.GetDatabase().ScriptEvaluateAsync(Script, [(RedisKey)$"{keyPrefix}:{bucket}"], [(RedisValue)(long)window.TotalMilliseconds]);
            if (count <= limit) return Lease.Ok;
            var retryAfter = TimeSpan.FromMilliseconds((bucket + 1) * (long)window.TotalMilliseconds - _lastUse.ToUnixTimeMilliseconds());
            return new Lease(false, retryAfter);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            log.LogWarning(ex, "rate limiter cannot reach Redis; {Action} the request", failOpen ? "allowing" : "refusing");
            return failOpen ? Lease.Ok : Lease.Down;
        }
    }

    private sealed class Lease(bool acquired, TimeSpan? retryAfter, bool unavailable = false) : RateLimitLease
    {
        public static readonly Lease Ok = new(true, null);
        public static readonly Lease NotYet = new(false, null);
        public static readonly Lease Down = new(false, TimeSpan.FromSeconds(5), unavailable: true);
        public override bool IsAcquired => acquired;
        public override IEnumerable<string> MetadataNames
        {
            get
            {
                if (retryAfter is not null) yield return MetadataName.RetryAfter.Name;
                if (unavailable) yield return Unavailable.Name;
            }
        }
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            if (metadataName == MetadataName.RetryAfter.Name && retryAfter is not null) { metadata = retryAfter.Value; return true; }
            if (metadataName == Unavailable.Name && unavailable) { metadata = true; return true; }
            metadata = null; return false;
        }
    }
}

public sealed record RateLimitOptions
{
    public int AuthPerMinute { get; init; } = 10;
    public int SessionPerMinute { get; init; } = 300;
    public int RegisterPerHour { get; init; } = 20;
    public int UserPerMinute { get; init; } = 600;
    public int PublicPerMinute { get; init; } = 60;
}

public static class RateLimits
{
    public static void AddRedisRateLimiter(this IServiceCollection services, IConfiguration config)
    {
        var o = config.GetOptions<RateLimitOptions>("RateLimits");
        services.AddRateLimiter(r =>
        {
            r.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            r.OnRejected = (ctx, _) =>
            {
                if (ctx.Lease.TryGetMetadata(RedisWindowLimiter.Unavailable, out var down) && down)
                    ctx.HttpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var after))
                    ctx.HttpContext.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(after.TotalSeconds)).ToString();
                return ValueTask.CompletedTask;
            };
            r.AddPolicy("auth", ctx => Partition(ctx, "auth", Address(ctx), o.AuthPerMinute, TimeSpan.FromMinutes(1), failOpen: false));
            r.AddPolicy("session", ctx => Partition(ctx, "session", Address(ctx), o.SessionPerMinute, TimeSpan.FromMinutes(1), failOpen: false));
            r.AddPolicy("register", ctx => Partition(ctx, "register", Address(ctx), o.RegisterPerHour, TimeSpan.FromHours(1), failOpen: false));
            r.AddPolicy("user", ctx => Partition(ctx, "user", ctx.User.FindFirst("sub")?.Value ?? Address(ctx), o.UserPerMinute, TimeSpan.FromMinutes(1)));
            r.AddPolicy("public", ctx => Partition(ctx, "public", Address(ctx), o.PublicPerMinute, TimeSpan.FromMinutes(1)));
        });
    }

    private static string Address(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "anon";

    private static RateLimitPartition<string> Partition(HttpContext ctx, string policy, string who, int limit, TimeSpan window, bool failOpen = true)
    {
        var redis = ctx.RequestServices.GetRequiredService<IConnectionMultiplexer>();
        var log = ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("ratelimit");
        return RateLimitPartition.Get($"{policy}:{who}", key => new RedisWindowLimiter(redis, $"rl:{key}", limit, window, log, failOpen));
    }
}
