using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ayence.Web;

public sealed record ServiceInfo(string Name);

public sealed record ProxyOptions
{
    public string[] KnownNetworks { get; init; } = [];
    public string[] KnownProxies { get; init; } = [];
}

public static class ServiceDefaults
{
    public static WebApplicationBuilder AddServiceDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        builder.Services.AddSingleton(new ServiceInfo(serviceName));
        builder.AddTelemetry(serviceName);
        builder.WebHost.ConfigureKestrel(k => k.AddServerHeader = false);
        builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNameCaseInsensitive = true);
        builder.Services.AddHealthChecks();

        var proxy = builder.Configuration.GetOptions<ProxyOptions>("Proxy");
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            o.KnownNetworks.Clear();
            o.KnownProxies.Clear();
            if (builder.Environment.IsDevelopment())
            {
                o.KnownProxies.Add(IPAddress.Loopback);
                o.KnownProxies.Add(IPAddress.IPv6Loopback);
            }
            foreach (var net in proxy.KnownNetworks)
                if (Microsoft.AspNetCore.HttpOverrides.IPNetwork.TryParse(net, out var network)) o.KnownNetworks.Add(network);
            foreach (var p in proxy.KnownProxies) if (IPAddress.TryParse(p, out var ip)) o.KnownProxies.Add(ip);
        });
        return builder;
    }

    public static T GetOptions<T>(this IConfiguration config, string section) where T : new() =>
        config.GetSection(section).Get<T>() ?? new T();

    public static Uri ServiceAddress(this IConfiguration config, string name, int localPort) =>
        new(config[$"Services:{name}"] ?? $"http://localhost:{localPort}");

    public static WebApplication UseServiceDefaults(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseRequestId();
        var info = app.Services.GetRequiredService<ServiceInfo>();

        app.MapGet("/health", () => Results.Ok(new { service = info.Name, status = "healthy" }));

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            ResponseWriter = async (ctx, report) =>
            {
                ctx.Response.ContentType = "application/json";
                await ctx.Response.WriteAsJsonAsync(new
                {
                    service = info.Name,
                    status = report.Status == HealthStatus.Healthy ? "ready" : "degraded",
                    checks = report.Entries.ToDictionary(e => e.Key, e => e.Value.Status.ToString().ToLowerInvariant()),
                });
            },
        });
        return app;
    }

    public static WebApplicationBuilder AddPostgres<TDb>(this WebApplicationBuilder builder, string name) where TDb : DbContext
    {
        var configured = builder.Configuration.GetConnectionString(name);
        var connection = configured
            ?? (builder.Environment.IsDevelopment()
                ? $"Host=localhost;Database=ayence_{name.ToLowerInvariant()};Username=ayence;Password=ayence"
                : throw new InvalidOperationException($"ConnectionStrings:{name} is not set. Provide it through the environment (ConnectionStrings__{name}) before starting in {builder.Environment.EnvironmentName}."));
        var csb = new Npgsql.NpgsqlConnectionStringBuilder(connection);
        if (!connection.Contains("Pool Size", StringComparison.OrdinalIgnoreCase) && !connection.Contains("Pooling", StringComparison.OrdinalIgnoreCase))
            csb.MaxPoolSize = 20;
        builder.Services.AddDbContext<TDb>((sp, o) => o.UseNpgsql(csb.ConnectionString).AddInterceptors(sp.GetServices<Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor>()));
        builder.Services.AddHealthChecks().AddDbContextCheck<TDb>("postgres");
        return builder;
    }

    private static bool IsConnectionFailure(Exception ex) => ex switch
    {
        System.Net.Sockets.SocketException or TimeoutException => true,
        Npgsql.PostgresException pg => pg.IsTransient,
        Npgsql.NpgsqlException n => n.IsTransient || n.InnerException is System.Net.Sockets.SocketException or System.IO.IOException,
        _ => false,
    };

    public static async Task MigrateAsync<TDb>(this WebApplication app) where TDb : DbContext
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        var log = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("migrations");
        var lockId = (long)System.IO.Hashing.XxHash64.HashToUInt64(System.Text.Encoding.UTF8.GetBytes("ayence.migrate." + typeof(TDb).Name));

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var creator = db.GetService<IRelationalDatabaseCreator>();
                if (!await creator.ExistsAsync()) await creator.CreateAsync();
                await db.Database.OpenConnectionAsync();
                try
                {
                    await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_lock({0})", lockId);
                    try
                    {
                        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
                        if (pending.Count > 0) log.LogInformation("applying {Count} migration(s): {Names}", pending.Count, string.Join(", ", pending));
                        await db.Database.MigrateAsync();
                    }
                    finally
                    {
                        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_unlock({0})", lockId);
                    }
                }
                finally
                {
                    await db.Database.CloseConnectionAsync();
                }
                return;
            }
            catch (Exception ex) when (attempt < 10 && IsConnectionFailure(ex))
            {
                log.LogWarning("database not ready ({Message}); retry {Attempt}/10", ex.Message, attempt);
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
            }
        }
    }
}
