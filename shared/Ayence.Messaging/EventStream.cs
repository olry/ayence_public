using System.Text.Json;
using Ayence.Contracts.Events;
using StackExchange.Redis;

namespace Ayence.Messaging;

public sealed record MessagingOptions
{
    public string Redis { get; init; } = "localhost:6379";
    public string Stream { get; init; } = "ayence.events";
    public int MaxLength { get; init; } = 100_000;
    public TimeSpan Poll { get; init; } = TimeSpan.FromSeconds(10);
    public int MaxAttempts { get; init; } = 5;
    public TimeSpan ReclaimAfter { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan ReclaimEvery { get; init; } = TimeSpan.FromSeconds(15);
}

public static class EventTypes
{
    private static readonly Dictionary<string, Type> Map = new()
    {
        [nameof(ItemsPublished)] = typeof(ItemsPublished),
        [nameof(ItemsRemoved)] = typeof(ItemsRemoved),
        [nameof(ReviewRecorded)] = typeof(ReviewRecorded),
        [nameof(MaterialExtracted)] = typeof(MaterialExtracted),
        [nameof(MaterialRemoved)] = typeof(MaterialRemoved),
        [nameof(UserDeleted)] = typeof(UserDeleted),
        [nameof(UserProfileChanged)] = typeof(UserProfileChanged),
        [nameof(CourseDeleted)] = typeof(CourseDeleted),
        [nameof(CoursePublished)] = typeof(CoursePublished),
        [nameof(ItemForked)] = typeof(ItemForked),
        [nameof(ItemReported)] = typeof(ItemReported),
    };

    public static IntegrationEvent? Deserialize(string type, string payload) =>
        Map.TryGetValue(type, out var t) ? JsonSerializer.Deserialize(payload, t, OutboxExtensions.Json) as IntegrationEvent : null;
}

public sealed class EventStream(IConnectionMultiplexer redis, MessagingOptions options)
{
    public string Name => options.Stream;

    public static RedisChannel Bell(string stream) => RedisChannel.Literal($"{stream}:bell");

    public async Task PublishAsync(OutboxMessage m)
    {
        var db = redis.GetDatabase();
        await db.StreamAddAsync(options.Stream,
        [
            new NameValueEntry("id", m.Id.ToString()),
            new NameValueEntry("type", m.Type),
            new NameValueEntry("occurredAt", m.OccurredAt.ToString("O")),
            new NameValueEntry("payload", m.Payload),
        ], maxLength: options.MaxLength, useApproximateMaxLength: true);
        await db.PublishAsync(Bell(options.Stream), "", CommandFlags.FireAndForget);
    }

    public static (Guid id, string type, string payload)? Read(StreamEntry e)
    {
        string? id = e["id"], type = e["type"], payload = e["payload"];
        return id is not null && type is not null && payload is not null && Guid.TryParse(id, out var g) ? (g, type, payload) : null;
    }
}
