using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Library.Domain;
using Ayence.Library.Persistence;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace Ayence.Library.Api;

public static class SourceIndexer
{
    public static async Task<bool> ApplyAsync(LibraryDbContext db, IMaterialGateway material, MaterialExtracted evt, CancellationToken ct)
    {
        if (await db.Processed.AnyAsync(p => p.EventId == evt.EventId, ct)) return false;

        var pages = await material.PagesAsync(evt.MaterialId.Value, evt.UploadedBy.Value, ct);
        var id = evt.MaterialId.Value;
        var source = await db.Sources.FindAsync([id], ct);
        if (source is null)
            db.Sources.Add(new Source { MaterialId = id, CourseId = evt.CourseId.Value, FileName = evt.FileName, PageCount = pages.Count, IndexedAt = DateTimeOffset.UtcNow });
        else
        {
            source.FileName = evt.FileName; source.PageCount = pages.Count; source.IndexedAt = DateTimeOffset.UtcNow;
        }
        await db.SourcePages.Where(p => p.MaterialId == id).ExecuteDeleteAsync(ct);
        db.SourcePages.AddRange(pages.Select(p => new SourcePage { MaterialId = id, CourseId = evt.CourseId.Value, Number = p.Number, Text = p.Text }));
        db.Processed.Add(new ProcessedEvent { EventId = evt.EventId, ProcessedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);
        return true;
    }

    public static async Task<bool> RemoveAsync(LibraryDbContext db, MaterialRemoved evt, CancellationToken ct)
    {
        if (await db.Processed.AnyAsync(p => p.EventId == evt.EventId, ct)) return false;
        await db.Sources.Where(s => s.MaterialId == evt.MaterialId.Value).ExecuteDeleteAsync(ct);
        db.Processed.Add(new ProcessedEvent { EventId = evt.EventId, ProcessedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public static class AccountCleanup
{
    public static async Task<bool> RenameAsync(LibraryDbContext db, UserProfileChanged evt, CancellationToken ct)
    {
        if (await db.Processed.AnyAsync(p => p.EventId == evt.EventId, ct)) return false;
        var uid = evt.UserId.Value;
        var person = await db.People.FindAsync([uid], ct);
        if (person is null) db.People.Add(new Person { UserId = uid, DisplayName = evt.DisplayName, ChangedAt = evt.OccurredAt });
        else if (evt.OccurredAt >= person.ChangedAt) { person.DisplayName = evt.DisplayName; person.ChangedAt = evt.OccurredAt; }
        db.Processed.Add(new ProcessedEvent { EventId = evt.EventId, ProcessedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);
        return true;
    }

    public static async Task<bool> ApplyAsync(LibraryDbContext db, UserDeleted evt, CancellationToken ct)
    {
        if (await db.Processed.AnyAsync(p => p.EventId == evt.EventId, ct)) return false;
        var uid = evt.UserId.Value;
        var now = DateTimeOffset.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var owned = await db.Courses.Where(c => c.OwnerId == uid).ToListAsync(ct);
        foreach (var course in owned)
        {
            var heir = await db.Members.Where(m => m.CourseId == course.Id && m.UserId != uid).OrderBy(m => m.JoinedAt).FirstOrDefaultAsync(ct);
            if (heir is not null)
            {
                course.OwnerId = heir.UserId;
                heir.Role = CourseRole.Owner;
            }
            else
            {
                db.Courses.Remove(course);
                await db.Sources.Where(s => s.CourseId == course.Id).ExecuteDeleteAsync(ct);
                db.Enqueue(new CourseDeleted(Guid.NewGuid(), now, new CourseId(course.Id)));
            }
        }
        await db.Members.Where(m => m.UserId == uid).ExecuteDeleteAsync(ct);
        await db.People.Where(p => p.UserId == uid).ExecuteDeleteAsync(ct);
        db.Processed.Add(new ProcessedEvent { EventId = evt.EventId, ProcessedAt = now });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}

public sealed class LibraryConsumer(IConnectionMultiplexer redis, MessagingOptions options, IServiceScopeFactory scopes, ILogger<LibraryConsumer> log)
    : Ayence.Messaging.StreamConsumer(redis, options, "library", log)
{
    protected override async Task HandleAsync(IntegrationEvent evt, CancellationToken ct)
    {
        if (evt is not (MaterialExtracted or MaterialRemoved or UserDeleted or UserProfileChanged)) return;
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        switch (evt)
        {
            case MaterialExtracted extracted:
                await SourceIndexer.ApplyAsync(db, scope.ServiceProvider.GetRequiredService<IMaterialGateway>(), extracted, ct);
                break;
            case MaterialRemoved removed:
                await SourceIndexer.RemoveAsync(db, removed, ct);
                break;
            case UserDeleted deleted:
                await AccountCleanup.ApplyAsync(db, deleted, ct);
                break;
            case UserProfileChanged changed:
                await AccountCleanup.RenameAsync(db, changed, ct);
                break;
        }
    }
}
