using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Material.Domain;
using Ayence.Material.Persistence;
using Ayence.Material.Storage;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Material.Extraction;

public sealed record ExtractionOptions
{
    public int Workers { get; init; } = 1;
    public TimeSpan StaleAfter { get; init; } = TimeSpan.FromMinutes(15);
}

public sealed class ExtractionWorker(IServiceScopeFactory scopes, ExtractionOptions options, ILogger<ExtractionWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (options.Workers <= 0) { log.LogInformation("extraction disabled in this replica"); return; }
        await Task.WhenAll(Enumerable.Range(0, options.Workers).Select(i => LoopAsync(i, ct)));
    }

    private async Task LoopAsync(int worker, CancellationToken ct)
    {
        var sinceSweep = DateTimeOffset.MinValue;
        while (!ct.IsCancellationRequested)
        {
            var didWork = false;
            try
            {
                using var scope = scopes.CreateScope();
                if (worker == 0 && DateTimeOffset.UtcNow - sinceSweep > TimeSpan.FromMinutes(1))
                {
                    await ReleaseStaleAsync(scope.ServiceProvider.GetRequiredService<MaterialDbContext>(), options.StaleAfter, log, ct);
                    sinceSweep = DateTimeOffset.UtcNow;
                }
                didWork = await RunOnceAsync(scope.ServiceProvider, log, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "extraction loop failed");
            }
            await Task.Delay(didWork ? 50 : 1000, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    public static async Task<int> ReleaseStaleAsync(MaterialDbContext db, TimeSpan staleAfter, ILogger log, CancellationToken ct)
    {
        var before = DateTimeOffset.UtcNow - staleAfter;
        var n = await db.Files.Where(f => f.Status == MaterialStatus.Extracting && f.ExtractionStartedAt != null && f.ExtractionStartedAt < before)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, MaterialStatus.Uploaded).SetProperty(f => f.ExtractionStartedAt, (DateTimeOffset?)null), ct);
        if (n > 0) log.LogWarning("released {Count} stale extraction claim(s)", n);
        return n;
    }

    public static async Task<bool> RunOnceAsync(IServiceProvider services, ILogger log, CancellationToken ct)
    {
        var db = services.GetRequiredService<MaterialDbContext>();
        var store = services.GetRequiredService<IBlobStore>();
        var extractors = services.GetServices<ITextExtractor>().ToList();

        var claimed = await ClaimAsync(db, ct);
        if (claimed is null) return false;
        var file = await db.Files.FindAsync([claimed.Value], ct);
        if (file is null) return true;

        try
        {
            var extractor = extractors.FirstOrDefault(x => x.Handles(file.ContentType))
                ?? throw new NotSupportedException($"No extractor for {file.ContentType}.");
            IReadOnlyList<string> pages;
            await using (var content = await store.OpenAsync(file.BlobKey, ct))
                pages = await extractor.ExtractAsync(content, ct);

            if (pages.Count == 0 || pages.All(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("No text layer found. Scanned documents need OCR, which is not available yet.");

            await db.Pages.Where(p => p.FileId == file.Id).ExecuteDeleteAsync(ct);
            db.Pages.AddRange(pages.Select((text, i) => new MaterialPage { FileId = file.Id, Number = i + 1, Text = text }));
            file.Status = MaterialStatus.Extracted;
            file.PageCount = pages.Count;
            file.Error = null;
            file.ExtractedAt = DateTimeOffset.UtcNow;
            file.ExtractionStartedAt = null;
            db.Enqueue(new MaterialExtracted(Guid.NewGuid(), file.ExtractedAt.Value, new CourseId(file.CourseId), new MaterialId(file.Id),
                new UserId(file.UploadedBy), file.FileName, file.PageCount));
            await db.SaveChangesAsync(ct);
            log.LogInformation("extracted {File} ({Pages} pages)", file.FileName, file.PageCount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            db.ChangeTracker.Clear();
            var failed = await db.Files.FindAsync([file.Id], ct);
            if (failed is not null)
            {
                failed.Status = MaterialStatus.Failed;
                failed.ExtractionStartedAt = null;
                failed.Error = ex.Message.Length <= 500 ? ex.Message : ex.Message[..500];
                await db.SaveChangesAsync(ct);
            }
            log.LogWarning(ex, "extraction failed for {File}", file.FileName);
        }
        return true;
    }

    private static async Task<Guid?> ClaimAsync(MaterialDbContext db, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var rows = await db.Database.SqlQuery<Guid>($"""
            UPDATE "Files" SET "Status" = {nameof(MaterialStatus.Extracting)}, "ExtractionStartedAt" = {now}
            WHERE "Id" = (
                SELECT "Id" FROM "Files" WHERE "Status" = {nameof(MaterialStatus.Uploaded)}
                ORDER BY "UploadedAt" LIMIT 1 FOR UPDATE SKIP LOCKED)
            RETURNING "Id" AS "Value"
            """).ToListAsync(ct);
        return rows.Count == 0 ? null : rows[0];
    }
}
