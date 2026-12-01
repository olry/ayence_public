using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Ayence.Messaging;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMessaging<TDb>(this IServiceCollection services, IConfiguration config, ProcessedPruner<TDb>? pruneProcessed = null) where TDb : DbContext
    {
        var options = config.GetSection("Messaging").Get<MessagingOptions>() ?? new();
        services.AddSingleton(options);
        services.AddSingleton(config.GetSection("Messaging").Get<HousekeepingOptions>() ?? new());
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(options.Redis + ",abortConnect=false"));
        services.AddSingleton<EventStream>();
        services.AddSingleton<Cache>();
        services.AddSingleton<OutboxBell>();
        services.AddSingleton<Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor>(sp => sp.GetRequiredService<OutboxBell>());
        services.AddHostedService<OutboxRelay<TDb>>();
        if (pruneProcessed is not null) services.AddSingleton(pruneProcessed);
        services.AddHostedService<Housekeeping<TDb>>();
        services.AddHealthChecks().AddCheck<RedisHealthCheck>("redis");
        return services;
    }
}
