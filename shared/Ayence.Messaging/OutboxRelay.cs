using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ayence.Messaging;

public sealed class OutboxBell : SaveChangesInterceptor
{
    private readonly SemaphoreSlim _rung = new(0);

    public void Ring() { if (_rung.CurrentCount == 0) _rung.Release(); }
    public Task WaitAsync(TimeSpan max, CancellationToken ct) => _rung.WaitAsync(max, ct);

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result) { Ring(); return result; }
    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default) { Ring(); return ValueTask.FromResult(result); }
}

public sealed class OutboxRelay<TDb>(IServiceScopeFactory scopes, EventStream stream, OutboxBell bell, MessagingOptions options, ILogger<OutboxRelay<TDb>> log) : BackgroundService
    where TDb : DbContext
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var sent = 0;
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<TDb>();
                var batch = await db.Set<OutboxMessage>().Where(m => m.PublishedAt == null).OrderBy(m => m.OccurredAt).Take(100).ToListAsync(ct);
                foreach (var m in batch)
                {
                    try
                    {
                        await stream.PublishAsync(m);
                        m.PublishedAt = DateTimeOffset.UtcNow;
                    }
                    catch (Exception ex)
                    {
                        m.Attempts++;
                        log.LogWarning(ex, "outbox publish failed for {Type} {Id} (attempt {Attempts})", m.Type, m.Id, m.Attempts);
                    }
                    sent++;
                }
                if (batch.Count > 0) await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "outbox relay loop failed");
            }
            if (sent > 0) await Task.Delay(100, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            else await bell.WaitAsync(options.Poll, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
