using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Messaging;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;

namespace Ayence.Tests;

public sealed class MessagingTests
{
    private sealed class TestConsumer(IConnectionMultiplexer redis, MessagingOptions options, Func<int, Task> handler)
        : Ayence.Messaging.StreamConsumer(redis, options, "test", NullLogger.Instance)
    {
        private int _calls;
        public int Calls => _calls;
        protected override Task HandleAsync(IntegrationEvent evt, CancellationToken ct) => handler(Interlocked.Increment(ref _calls));
    }

    private static OutboxMessage Row(IntegrationEvent evt) => new()
    {
        Id = evt.EventId, Type = evt.GetType().Name, Payload = JsonSerializer.Serialize(evt, evt.GetType(), OutboxExtensions.Json), OccurredAt = evt.OccurredAt,
    };

    private static async Task Until(Func<Task<bool>> condition, string what)
    {
        for (var i = 0; i < 100; i++) { if (await condition()) return; await Task.Delay(100); }
        throw new TimeoutException(what);
    }

    [Fact]
    public async Task Outbox_row_round_trips_through_a_redis_stream()
    {
        var options = new MessagingOptions { Stream = $"test.messaging.{Guid.NewGuid():N}" };
        var redis = await TestDb.Redis();
        var stream = new EventStream(redis, options);

        var evt = new ItemsPublished(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(Guid.NewGuid()),
            [new ItemSummary(new ItemId(Guid.NewGuid()), new TopicId(Guid.NewGuid()), "card", "Normal pH?")]);
        await stream.PublishAsync(Row(evt));

        var entries = await redis.GetDatabase().StreamRangeAsync(options.Stream);
        var read = EventStream.Read(Assert.Single(entries));
        Assert.NotNull(read);
        var back = Assert.IsType<ItemsPublished>(EventTypes.Deserialize(read!.Value.type, read.Value.payload));
        Assert.Equal(evt.EventId, back.EventId);
        Assert.Equal("Normal pH?", back.Items[0].Stem);

        await redis.GetDatabase().KeyDeleteAsync(options.Stream);
    }

    [Fact]
    public async Task An_idle_consumer_is_woken_by_the_publish_not_the_poll()
    {
        var options = new MessagingOptions { Stream = $"test.bell.{Guid.NewGuid():N}", Poll = TimeSpan.FromMinutes(5) };
        var redis = await TestDb.Redis();
        var consumer = new TestConsumer(redis, options, _ => Task.CompletedTask);
        await consumer.StartAsync(default);
        try
        {
            await Task.Delay(500);
            await new EventStream(redis, options).PublishAsync(Row(new ReviewRecorded(Guid.NewGuid(), DateTimeOffset.UtcNow, new UserId(Guid.NewGuid()), new ItemId(Guid.NewGuid()), 3, true)));
            await Until(() => Task.FromResult(consumer.Calls == 1), "the idle consumer to be woken");
        }
        finally
        {
            await consumer.StopAsync(default);
            await redis.GetDatabase().KeyDeleteAsync(options.Stream);
        }
    }

    private static async Task WithConsumer(int maxAttempts, Func<int, Task> handler, Func<string, IDatabase, TestConsumer, Task> check)
    {
        var options = new MessagingOptions
        {
            Stream = $"test.resilience.{Guid.NewGuid():N}",
            Poll = TimeSpan.FromMilliseconds(50),
            ReclaimAfter = TimeSpan.FromMilliseconds(200),
            ReclaimEvery = TimeSpan.FromMilliseconds(100),
            MaxAttempts = maxAttempts,
        };
        var redis = await TestDb.Redis();
        var db = redis.GetDatabase();
        await new EventStream(redis, options).PublishAsync(Row(new ReviewRecorded(Guid.NewGuid(), DateTimeOffset.UtcNow, new UserId(Guid.NewGuid()), new ItemId(Guid.NewGuid()), 3, true)));

        var consumer = new TestConsumer(redis, options, handler);
        await consumer.StartAsync(default);
        try
        {
            await check(options.Stream, db, consumer);
        }
        finally
        {
            await consumer.StopAsync(default);
            await db.KeyDeleteAsync([(RedisKey)options.Stream, options.Stream + ".dead", $"{options.Stream}:test:attempts"]);
        }
    }

    [Fact]
    public Task A_failed_handler_is_retried_and_the_entry_acknowledged_once_it_succeeds() =>
        WithConsumer(5, call => call == 1 ? throw new InvalidOperationException("first time fails") : Task.CompletedTask, async (stream, db, consumer) =>
        {
            await Until(async () => consumer.Calls >= 2 && (await db.StreamPendingAsync(stream, "test")).PendingMessageCount == 0, "retry never succeeded");
            Assert.Equal(0, await db.StreamLengthAsync(stream + ".dead"));
        });

    [Fact]
    public Task An_entry_that_keeps_failing_is_dead_lettered_and_acknowledged() =>
        WithConsumer(2, _ => throw new InvalidOperationException("always fails"), async (stream, db, consumer) =>
        {
            await Until(async () => await db.StreamLengthAsync(stream + ".dead") == 1, "never dead-lettered");
            await Until(async () => (await db.StreamPendingAsync(stream, "test")).PendingMessageCount == 0, "still pending");
            Assert.Equal(2, consumer.Calls);
            var dead = await db.StreamRangeAsync(stream + ".dead");
            Assert.Contains(dead[0].Values, v => v.Name == "error" && ((string)v.Value!).Contains("always fails"));
            Assert.Equal(0, await db.HashLengthAsync($"{stream}:test:attempts"));
        });
}
