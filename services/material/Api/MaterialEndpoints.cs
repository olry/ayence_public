using System.Security.Cryptography;
using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Material.Domain;
using Ayence.Material.Extraction;
using Ayence.Material.Persistence;
using Ayence.Material.Storage;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Material.Api;

public static class MaterialEndpoints
{
    public const long MaxUploadBytes = 64L * 1024 * 1024;

    public static void MapMaterialApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1");

        api.MapGet("/courses/{courseId:guid}/files", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, Guid courseId, CancellationToken ct) =>
        {
            if (!await library.IsMemberAsync(ctx.UserId(), courseId, ct)) return Results.StatusCode(StatusCodes.Status403Forbidden);
            var rows = await db.Files.Where(f => f.CourseId == courseId).OrderBy(f => f.UploadedAt).ToListAsync(ct);
            return Results.Ok(rows.Select(ToDto).ToList());
        });

        api.MapPost("/courses/{courseId:guid}/files", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, IBlobStore store, StorageOptions storage, Guid courseId, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            if (!await library.IsMemberAsync(user, courseId, ct)) return Results.StatusCode(StatusCodes.Status403Forbidden);
            if (!ctx.Request.HasFormContentType) return Results.BadRequest(new { message = "Send multipart/form-data with a 'file' part." });
            var form = await ctx.Request.ReadFormAsync(ct);
            var upload = form.Files.GetFile("file");
            if (upload is null || upload.Length == 0) return Results.BadRequest(new { message = "Send multipart/form-data with a 'file' part." });
            if (upload.Length > MaxUploadBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            var used = await db.Files.Where(f => f.CourseId == courseId).SumAsync(f => f.Bytes, ct);
            if (used + upload.Length > storage.MaxCourseBytes)
                return Results.Json(new { code = "quota_exceeded", message = $"This course is at its storage limit of {storage.MaxCourseBytes / (1024 * 1024)} MB. Remove a file to make room." }, statusCode: StatusCodes.Status413PayloadTooLarge);

            var fileName = Path.GetFileName(upload.FileName).Trim();
            if (fileName.Length is 0 or > 255) return Results.BadRequest(new { message = "File name is required (255 characters at most)." });
            var contentType = Extractors.ContentTypeFor(fileName);
            if (contentType is null) return Results.BadRequest(new { message = $"Unsupported file type. Accepted: {Extractors.AcceptedList}." });

            var key = Guid.NewGuid().ToString("N");
            string sha;
            await using (var input = upload.OpenReadStream())
            {
                using var hasher = SHA256.Create();
                await using var hashing = new CryptoStream(input, hasher, CryptoStreamMode.Read);
                await store.PutAsync(key, hashing, ct);
                sha = Convert.ToHexString(hasher.Hash!).ToLowerInvariant();
            }

            var existing = await db.Files.FirstOrDefaultAsync(f => f.CourseId == courseId && f.Sha256 == sha, ct);
            if (existing is not null)
            {
                await store.DeleteAsync(key, ct);
                return Results.Ok(ToDto(existing));
            }

            var file = new MaterialFile
            {
                Id = Guid.NewGuid(), CourseId = courseId, UploadedBy = user, FileName = fileName, ContentType = contentType,
                Bytes = upload.Length, Sha256 = sha, BlobKey = key, UploadedAt = DateTimeOffset.UtcNow,
            };
            db.Files.Add(file);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/v1/files/{file.Id}", ToDto(file));
        });

        api.MapGet("/files/{id:guid}", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, Guid id, CancellationToken ct) =>
        {
            var (file, fail) = await Authorize(ctx, db, library, id, ct);
            return fail ?? Results.Ok(ToDto(file!));
        });

        api.MapGet("/files/{id:guid}/pages", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, Guid id, CancellationToken ct) =>
        {
            var (file, fail) = await Authorize(ctx, db, library, id, ct);
            if (fail is not null) return fail;
            return Results.Ok(await PagesOf(db, id, ct));
        });

        api.MapGet("/files/{id:guid}/text", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, Guid id, CancellationToken ct) =>
        {
            var (file, fail) = await Authorize(ctx, db, library, id, ct);
            if (fail is not null) return fail;
            var pages = await PagesOf(db, id, ct);
            var text = string.Join("\n\n", pages.Select(p => $"[{file!.FileName} p.{p.Number}]\n{p.Text}"));
            return Results.Text(text, "text/plain; charset=utf-8");
        });

        api.MapPost("/files/{id:guid}/extract", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, Guid id, CancellationToken ct) =>
        {
            var (file, fail) = await Authorize(ctx, db, library, id, ct);
            if (fail is not null) return fail;
            if (file!.Status == MaterialStatus.Extracting) return Results.Conflict(new { message = "Extraction is already running." });
            file.Status = MaterialStatus.Uploaded;
            file.Error = null;
            await db.SaveChangesAsync(ct);
            return Results.Accepted($"/v1/files/{id}", ToDto(file));
        });

        api.MapDelete("/files/{id:guid}", async (HttpContext ctx, MaterialDbContext db, ILibraryGateway library, IBlobStore store, Guid id, CancellationToken ct) =>
        {
            var (file, fail) = await Authorize(ctx, db, library, id, ct);
            if (fail is not null) return fail;
            db.Files.Remove(file!);
            db.Enqueue(new MaterialRemoved(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(file!.CourseId), new MaterialId(file.Id)));
            await db.SaveChangesAsync(ct);
            await store.DeleteAsync(file.BlobKey, ct);
            return Results.NoContent();
        });
    }

    private static async Task<(MaterialFile? file, IResult? fail)> Authorize(HttpContext ctx, MaterialDbContext db, ILibraryGateway library, Guid id, CancellationToken ct)
    {
        var file = await db.Files.FindAsync([id], ct);
        if (file is null) return (null, Results.NotFound(new { message = $"No material '{id}'." }));
        if (!await library.IsMemberAsync(ctx.UserId(), file.CourseId, ct)) return (null, Results.StatusCode(StatusCodes.Status403Forbidden));
        return (file, null);
    }

    private static Task<List<PageDto>> PagesOf(MaterialDbContext db, Guid fileId, CancellationToken ct) =>
        db.Pages.Where(p => p.FileId == fileId).OrderBy(p => p.Number).Select(p => new PageDto(p.Number, p.Text)).ToListAsync(ct);

    private static FileDto ToDto(MaterialFile f) => new(
        f.Id, f.CourseId, f.UploadedBy, f.FileName, f.ContentType, f.Bytes, f.Sha256,
        f.Status.ToString().ToLowerInvariant(), f.PageCount, f.Error, f.UploadedAt, f.ExtractedAt);
}

public sealed record FileDto(
    Guid Id, Guid CourseId, Guid UploadedBy, string FileName, string ContentType, long Bytes, string Sha256,
    string Status, int PageCount, string? Error, DateTimeOffset UploadedAt, DateTimeOffset? ExtractedAt);

public sealed record PageDto(int Number, string Text);
