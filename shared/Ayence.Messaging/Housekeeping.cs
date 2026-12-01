using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ayence.Messaging;

public sealed record HousekeepingOptions
{
    public TimeSpan KeepPublishedFor { get; init; } = TimeSpan.FromDays(7);
    public TimeSpan KeepProcessedFor { get; init; } = TimeSpan.FromDays(90);
    public TimeSpan Every { get; init; } = TimeSpan.FromHours(1);
}

public delegate Task<int> ProcessedPruner<in TDb>(TDb db, DateTimeOffset olderThan, CancellationToken ct) where TDb : DbContext;

public sealed class Housekeeping<TDb>(IServiceScopeFactory scopes, HousekeepingOptions options, ILogger<Housekeeping<TDb>> log, ProcessedPruner<TDb>? processed = null)
    : BackgroundService where TDb : DbContext
{
    private const int Batch = 5000;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        while (!ct.IsCancellationRequested)
        {
            try { await RunOnceAsync(ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { log.LogWarning(ex, "housekeeping failed"); }
            await Task.Delay(options.Every, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        var now = DateTimeOffset.UtcNow;

        var outbox = 0;
        int n;
        do
        {
            var before = now - options.KeepPublishedFor;
            var ids = await db.Set<OutboxMessage>().Where(m => m.PublishedAt != null && m.PublishedAt < before).Select(m => m.Id).Take(Batch).ToListAsync(ct);
            n = ids.Count == 0 ? 0 : await db.Set<OutboxMessage>().Where(m => ids.Contains(m.Id)).ExecuteDeleteAsync(ct);
            outbox += n;
        } while (n == Batch && !ct.IsCancellationRequested);

        var pruned = processed is null ? 0 : await processed(db, now - options.KeepProcessedFor, ct);
        if (outbox + pruned > 0) log.LogInformation("housekeeping: removed {Outbox} published outbox rows and {Processed} processed-event ids", outbox, pruned);
    }
}
