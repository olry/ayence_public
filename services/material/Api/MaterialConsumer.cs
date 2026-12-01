using Ayence.Contracts.Events;
using Ayence.Material.Domain;
using Ayence.Material.Persistence;
using Ayence.Material.Storage;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace Ayence.Material.Api;

public static class MaterialCleanup
{
    public static async Task<bool> CourseDeletedAsync(MaterialDbContext db, IBlobStore store, CourseDeleted evt, CancellationToken ct)
    {
        if (await db.Processed.AnyAsync(p => p.EventId == evt.EventId, ct)) return false;
        var cid = evt.CourseId.Value;
        var keys = await db.Files.Where(f => f.CourseId == cid).Select(f => f.BlobKey).ToListAsync(ct);
        await db.Files.Where(f => f.CourseId == cid).ExecuteDeleteAsync(ct);
        db.Processed.Add(new ProcessedEvent { EventId = evt.EventId, ProcessedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);
        foreach (var key in keys) await store.DeleteAsync(key, ct);
        return true;
    }
}

public sealed class MaterialConsumer(IConnectionMultiplexer redis, MessagingOptions options, IServiceScopeFactory scopes, ILogger<MaterialConsumer> log)
    : Ayence.Messaging.StreamConsumer(redis, options, "material", log)
{
    protected override async Task HandleAsync(IntegrationEvent evt, CancellationToken ct)
    {
        if (evt is not CourseDeleted deleted) return;
        using var scope = scopes.CreateScope();
        await MaterialCleanup.CourseDeletedAsync(
            scope.ServiceProvider.GetRequiredService<MaterialDbContext>(),
            scope.ServiceProvider.GetRequiredService<IBlobStore>(), deleted, ct);
    }
}
