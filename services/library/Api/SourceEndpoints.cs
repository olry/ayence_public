using Ayence.Library.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Library.Api;

public static class SourceEndpoints
{
    private const string Language = "english";

    public static void MapSourceApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1");

        api.MapGet("/courses/{courseId:guid}/sources", async (HttpContext ctx, LibraryDbContext db, Guid courseId) =>
        {
            var (_, _, fail) = await LibraryEndpoints.Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var rows = await db.Sources.Where(s => s.CourseId == courseId).OrderBy(s => s.FileName)
                .Select(s => new SourceDto(s.MaterialId, s.FileName, s.PageCount, s.IndexedAt)).ToListAsync();
            return Results.Ok(rows);
        });

        api.MapGet("/courses/{courseId:guid}/search", async (HttpContext ctx, LibraryDbContext db, Guid courseId, string? q, int? limit) =>
        {
            var (_, _, fail) = await LibraryEndpoints.Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            if (string.IsNullOrWhiteSpace(q)) return Results.BadRequest(new { message = "q is required." });
            var take = Math.Clamp(limit ?? 10, 1, 50);

            var hits = await db.SourcePages
                .Where(p => p.CourseId == courseId && p.SearchVector.Matches(EF.Functions.PlainToTsQuery(Language, q)))
                .Select(p => new { p.MaterialId, p.Number, p.Text, Rank = p.SearchVector.Rank(EF.Functions.PlainToTsQuery(Language, q)) })
                .OrderByDescending(x => x.Rank).ThenBy(x => x.MaterialId).ThenBy(x => x.Number)
                .Take(take).ToListAsync();
            var names = await db.Sources.Where(s => s.CourseId == courseId).ToDictionaryAsync(s => s.MaterialId, s => s.FileName);
            return Results.Ok(hits.Select(h => new SearchHit(h.MaterialId, names.GetValueOrDefault(h.MaterialId, ""), h.Number, Snippet(h.Text, q), h.Rank)).ToList());
        });

        api.MapGet("/sources/{materialId:guid}/pages/{number:int}", async (HttpContext ctx, LibraryDbContext db, Guid materialId, int number) =>
        {
            var source = await db.Sources.FindAsync(materialId);
            if (source is null) return Results.NotFound(new { message = $"No source '{materialId}'." });
            var (_, _, fail) = await LibraryEndpoints.Authorize(ctx, db, source.CourseId);
            if (fail is not null) return fail;
            var page = await db.SourcePages.FindAsync(materialId, number);
            return page is null ? Results.NotFound(new { message = $"No page {number}." }) : Results.Ok(new SourcePageDto(materialId, source.FileName, number, page.Text));
        });
    }

    private static string Snippet(string text, string q, int width = 240)
    {
        var terms = q.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var at = terms.Select(t => text.IndexOf(t, StringComparison.OrdinalIgnoreCase)).Where(i => i >= 0).DefaultIfEmpty(-1).Min();
        var start = at < 0 ? 0 : Math.Max(0, at - width / 3);
        var slice = text.Substring(start, Math.Min(width, text.Length - start)).Replace('\n', ' ');
        return (start > 0 ? "..." : "") + slice + (start + width < text.Length ? "..." : "");
    }
}

public sealed record SourceDto(Guid MaterialId, string FileName, int PageCount, DateTimeOffset IndexedAt);
public sealed record SearchHit(Guid MaterialId, string FileName, int Page, string Snippet, float Rank);
public sealed record SourcePageDto(Guid MaterialId, string FileName, int Number, string Text);
