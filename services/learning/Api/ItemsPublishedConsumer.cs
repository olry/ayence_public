using Ayence.Contracts.Events;
using Ayence.Learning.Domain;
using Ayence.Learning.Persistence;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Ayence.Learning.Api;

public static class ItemsPublishedHandler
{
    public static Task<bool> ApplyAsync(LearningDbContext db, ItemsPublished evt, CancellationToken ct) =>
        Idempotent.OnceAsync(db, evt, async () =>
        {
            var ids = evt.Items.Select(i => i.ItemId.Value).ToList();
            var existing = await db.Items.Where(i => ids.Contains(i.ItemId)).ToDictionaryAsync(i => i.ItemId, ct);
            foreach (var it in evt.Items)
            {
                if (existing.TryGetValue(it.ItemId.Value, out var row))
                {
                    row.TopicId = it.TopicId.Value; row.Type = it.Type; row.Stem = it.Stem; row.CourseId = evt.CourseId.Value;
                }
                else
                {
                    db.Items.Add(new Domain.ItemSummary { ItemId = it.ItemId.Value, CourseId = evt.CourseId.Value, TopicId = it.TopicId.Value, Type = it.Type, Stem = it.Stem });
                }
            }
        }, ct);
}

public static class LearningCleanup
{
    public static Task<bool> ItemsRemovedAsync(LearningDbContext db, ItemsRemoved evt, CancellationToken ct) =>
        Idempotent.OnceAsync(db, evt, async () =>
        {
            var ids = evt.Items.Select(i => i.Value).ToList();
            await db.States.Where(s => ids.Contains(s.ItemId)).ExecuteDeleteAsync(ct);
            await db.Items.Where(i => ids.Contains(i.ItemId)).ExecuteDeleteAsync(ct);
        }, ct);

    public static Task<bool> UserDeletedAsync(LearningDbContext db, UserDeleted evt, CancellationToken ct) =>
        Idempotent.OnceAsync(db, evt, async () =>
        {
            var uid = evt.UserId.Value;
            await db.States.Where(s => s.UserId == uid).ExecuteDeleteAsync(ct);
            await db.Reviews.Where(r => r.UserId == uid).ExecuteDeleteAsync(ct);
            await db.Exams.Where(e => e.UserId == uid).ExecuteDeleteAsync(ct);
        }, ct);

    public static Task<bool> CourseDeletedAsync(LearningDbContext db, CourseDeleted evt, CancellationToken ct) =>
        Idempotent.OnceAsync(db, evt, async () =>
        {
            var cid = evt.CourseId.Value;
            await db.States.Where(s => s.CourseId == cid).ExecuteDeleteAsync(ct);
            await db.Items.Where(i => i.CourseId == cid).ExecuteDeleteAsync(ct);
        }, ct);
}

internal static class Idempotent
{
    public static async Task<bool> OnceAsync(LearningDbContext db, IntegrationEvent evt, Func<Task> work, CancellationToken ct)
    {
        if (await db.Processed.AnyAsync(p => p.EventId == evt.EventId, ct)) return false;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await work();
        db.Processed.Add(new ProcessedEvent { EventId = evt.EventId, ProcessedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}

public sealed class LearningConsumer(IConnectionMultiplexer redis, MessagingOptions options, IServiceScopeFactory scopes, LearningCache cache, ILogger<LearningConsumer> log)
    : Ayence.Messaging.StreamConsumer(redis, options, "learning", log)
{
    protected override async Task HandleAsync(IntegrationEvent evt, CancellationToken ct)
    {
        if (evt is not (ItemsPublished or ItemsRemoved or UserDeleted or CourseDeleted)) return;
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
        switch (evt)
        {
            case ItemsPublished published:
                if (await ItemsPublishedHandler.ApplyAsync(db, published, ct)) await cache.BumpCourseAsync(published.CourseId.Value);
                break;
            case ItemsRemoved removed:
                if (await LearningCleanup.ItemsRemovedAsync(db, removed, ct)) await cache.BumpCourseAsync(removed.CourseId.Value);
                break;
            case UserDeleted deleted:
                if (await LearningCleanup.UserDeletedAsync(db, deleted, ct)) await cache.BumpUserAsync(deleted.UserId.Value);
                break;
            case CourseDeleted course:
                if (await LearningCleanup.CourseDeletedAsync(db, course, ct)) await cache.BumpCourseAsync(course.CourseId.Value);
                break;
        }
    }
}
