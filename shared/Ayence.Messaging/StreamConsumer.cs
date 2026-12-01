using Ayence.Contracts.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Ayence.Messaging;

public abstract class StreamConsumer(IConnectionMultiplexer redis, MessagingOptions options, string group, ILogger log) : BackgroundService
{
    protected abstract Task HandleAsync(IntegrationEvent evt, CancellationToken ct);

    private readonly string _consumer = $"{group}-{Environment.MachineName}-{Environment.ProcessId}";
    private string AttemptsKey => $"{options.Stream}:{group}:attempts";
    private string DeadStream => $"{options.Stream}.dead";

    private readonly SemaphoreSlim _bell = new(0);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var db = redis.GetDatabase();
        await EnsureGroupAsync(db, ct);
        await redis.GetSubscriber().SubscribeAsync(EventStream.Bell(options.Stream), (_, _) => { if (_bell.CurrentCount == 0) _bell.Release(); });

        var nextReclaim = DateTimeOffset.MinValue;
        var position = "0";
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (DateTimeOffset.UtcNow >= nextReclaim)
                {
                    await ReclaimAsync(db, ct);
                    nextReclaim = DateTimeOffset.UtcNow + options.ReclaimEvery;
                }

                var entries = await db.StreamReadGroupAsync(options.Stream, group, _consumer, position, count: 50);
                if (entries.Length == 0)
                {
                    if (position == "0") { position = ">"; continue; }
                    await _bell.WaitAsync(options.Poll, ct);
                    continue;
                }
                foreach (var e in entries) await ProcessAsync(db, e, retry: position == "0", ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "{Group} stream read failed", group);
                await Task.Delay(1000, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task EnsureGroupAsync(IDatabase db, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                try { await db.StreamCreateConsumerGroupAsync(options.Stream, group, StreamPosition.Beginning, createStream: true); }
                catch (RedisServerException ex) when (ex.Message.Contains("BUSYGROUP")) { }
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "{Group} cannot reach the stream yet", group);
                await Task.Delay(2000, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task ProcessAsync(IDatabase db, StreamEntry e, bool retry, CancellationToken ct)
    {
        var read = EventStream.Read(e);
        var evt = read is null ? null : EventTypes.Deserialize(read.Value.type, read.Value.payload);
        if (evt is null)
        {
            await db.StreamAcknowledgeAsync(options.Stream, group, e.Id);
            return;
        }
        try
        {
            await HandleAsync(evt, ct);
            await db.StreamAcknowledgeAsync(options.Stream, group, e.Id);
            if (retry) await db.HashDeleteAsync(AttemptsKey, e.Id.ToString());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var attempts = await db.HashIncrementAsync(AttemptsKey, e.Id.ToString());
            if (attempts >= options.MaxAttempts)
            {
                var error = ex.ToString();
                log.LogError(ex, "{Group} gave up on {Type} {Id} after {Attempts} attempts; dead-lettered", group, read!.Value.type, read.Value.id, attempts);
                await db.StreamAddAsync(DeadStream,
                [
                    new NameValueEntry("group", group), new NameValueEntry("entry", e.Id.ToString()),
                    new NameValueEntry("id", read.Value.id.ToString()), new NameValueEntry("type", read.Value.type),
                    new NameValueEntry("payload", read.Value.payload), new NameValueEntry("error", error[..Math.Min(error.Length, 2000)]),
                ], maxLength: 10_000, useApproximateMaxLength: true);
                await db.StreamAcknowledgeAsync(options.Stream, group, e.Id);
                await db.HashDeleteAsync(AttemptsKey, e.Id.ToString());
            }
            else
            {
                log.LogError(ex, "{Group} failed on {Type} {Id} (attempt {Attempts}); will retry", group, read!.Value.type, read.Value.id, attempts);
            }
        }
    }

    private async Task ReclaimAsync(IDatabase db, CancellationToken ct)
    {
        var start = "0-0";
        while (!ct.IsCancellationRequested)
        {
            var result = await db.StreamAutoClaimAsync(options.Stream, group, _consumer, (long)options.ReclaimAfter.TotalMilliseconds, start, count: 50);
            foreach (var e in result.ClaimedEntries) await ProcessAsync(db, e, retry: true, ct);
            if (result.NextStartId == "0-0" || result.ClaimedEntries.Length == 0) break;
            start = result.NextStartId!;
        }

        try
        {
            foreach (var c in await db.StreamConsumerInfoAsync(options.Stream, group))
            {
                if (c.Name == _consumer || c.PendingMessageCount > 0 || c.IdleTimeInMilliseconds < TimeSpan.FromDays(1).TotalMilliseconds) continue;
                await db.StreamDeleteConsumerAsync(options.Stream, group, c.Name);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogDebug(ex, "{Group} consumer cleanup skipped", group);
        }
    }
}
