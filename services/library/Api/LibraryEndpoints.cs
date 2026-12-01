using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ayence.Library.Anki;
using Ayence.Library.Domain;
using Ayence.Library.Persistence;
using Ayence.Library.Validation;
using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Library.Api;

public static class LibraryEndpoints
{
    public const int MaxItemsPerRequest = 2_000;

    private static readonly JsonSerializerOptions PayloadJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static void MapLibraryApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1");

        api.MapGet("/courses", async (HttpContext ctx, LibraryDbContext db) =>
        {
            var user = ctx.UserId();
            var rows = await db.Members.Where(m => m.UserId == user)
                .Join(db.Courses, m => m.CourseId, c => c.Id, (m, c) => new { m.Role, c })
                .OrderBy(x => x.c.CreatedAt).ToListAsync();
            var ids = rows.Select(r => r.c.Id).ToList();
            var topicCounts = await db.Topics.Where(t => ids.Contains(t.CourseId)).GroupBy(t => t.CourseId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            var itemCounts = await db.Items.Where(i => ids.Contains(i.CourseId)).GroupBy(i => i.CourseId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            return Results.Ok(rows.Select(r => ToDto(r.c, r.Role, topicCounts.GetValueOrDefault(r.c.Id), itemCounts.GetValueOrDefault(r.c.Id))).ToList());
        });

        api.MapPost("/courses", async (HttpContext ctx, LibraryDbContext db, CreateCourse body) =>
        {
            if (string.IsNullOrWhiteSpace(body.Name)) return Results.BadRequest(new { message = "Name is required." });
            var user = ctx.UserId();
            var now = DateTimeOffset.UtcNow;
            var course = new Course
            {
                Id = Guid.NewGuid(), OwnerId = user, Name = body.Name.Trim(),
                Subject = body.Subject ?? "", Curriculum = body.Curriculum ?? "", Units = body.Units ?? "",
                ExamStyle = body.ExamStyle ?? "", Language = body.Language ?? "en", CreatedAt = now,
                Members = [new CourseMember { UserId = user, Role = CourseRole.Owner, JoinedAt = now }],
            };
            db.Courses.Add(course);
            await db.SaveChangesAsync();
            return Results.Created($"/v1/courses/{course.Id}", await ToDto(db, course, CourseRole.Owner));
        });

        api.MapGet("/courses/{courseId:guid}", async (HttpContext ctx, LibraryDbContext db, Guid courseId) =>
        {
            var (course, role, fail) = await Authorize(ctx, db, courseId);
            return fail ?? Results.Ok(await ToDto(db, course!, role!.Value));
        });

        api.MapPatch("/courses/{courseId:guid}", async (HttpContext ctx, LibraryDbContext db, Guid courseId, UpdateCourse body) =>
        {
            var (course, fail) = await AuthorizeOwner(ctx, db, courseId);
            if (fail is not null) return fail;
            if (body.Name is not null)
            {
                var name = body.Name.Trim();
                if (name.Length is 0 or > 200) return Results.BadRequest(new { message = "Name must be 1 to 200 characters." });
                course!.Name = name;
            }
            if (body.Code is not null)
            {
                var code = body.Code.Trim();
                if (code.Length > 40) return Results.BadRequest(new { message = "Keep the code under 40 characters." });
                course!.Code = code;
            }
            if (body.ExamOn is not null)
            {
                if (body.ExamOn.Length == 0) course!.ExamOn = null;
                else if (DateOnly.TryParseExact(body.ExamOn, "yyyy-MM-dd", out var day)) course!.ExamOn = day;
                else return Results.BadRequest(new { message = "The exam date must be yyyy-MM-dd." });
            }
            await db.SaveChangesAsync();
            return Results.Ok(await ToDto(db, course!, CourseRole.Owner));
        });

        api.MapGet("/courses/{courseId:guid}/invites", async (HttpContext ctx, LibraryDbContext db, Guid courseId) =>
        {
            var (_, fail) = await AuthorizeOwner(ctx, db, courseId);
            if (fail is not null) return fail;
            var now = DateTimeOffset.UtcNow;
            var rows = await db.Invites.Where(i => i.CourseId == courseId && i.RevokedAt == null).OrderByDescending(i => i.CreatedAt).ToListAsync();
            return Results.Ok(rows.Where(i => i.IsActive(now)).Select(i => new InviteDto(i.Code, i.CreatedAt, i.ExpiresAt, i.Uses)).ToList());
        });

        api.MapPost("/courses/{courseId:guid}/invites", async (HttpContext ctx, LibraryDbContext db, Guid courseId, CreateInvite body) =>
        {
            var (_, fail) = await AuthorizeOwner(ctx, db, courseId);
            if (fail is not null) return fail;
            if (body.ExpiresInDays is < 1 or > 365) return Results.BadRequest(new { message = "Expiry must be 1 to 365 days, or none." });
            var now = DateTimeOffset.UtcNow;
            var invite = new CourseInvite { Code = NewCode(), CourseId = courseId, CreatedBy = ctx.UserId(), CreatedAt = now, ExpiresAt = body.ExpiresInDays is int d ? now.AddDays(d) : null };
            db.Invites.Add(invite);
            await db.SaveChangesAsync();
            return Results.Created($"/v1/join/{invite.Code}", new InviteDto(invite.Code, invite.CreatedAt, invite.ExpiresAt, 0));
        });

        api.MapDelete("/courses/{courseId:guid}/invites/{code}", async (HttpContext ctx, LibraryDbContext db, Guid courseId, string code) =>
        {
            var (_, fail) = await AuthorizeOwner(ctx, db, courseId);
            if (fail is not null) return fail;
            var invite = await db.Invites.FirstOrDefaultAsync(i => i.Code == code && i.CourseId == courseId);
            if (invite is null) return Results.NotFound(new { message = "No such invite." });
            invite.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        api.MapPost("/join/{code}", async (HttpContext ctx, LibraryDbContext db, string code) =>
        {
            var now = DateTimeOffset.UtcNow;
            var invite = await db.Invites.FirstOrDefaultAsync(i => i.Code == code);
            if (invite is null || !invite.IsActive(now)) return Results.NotFound(new { message = "This invite link is not valid any more. Ask for a new one." });
            var course = await db.Courses.FindAsync(invite.CourseId);
            if (course is null) return Results.NotFound(new { message = "This course no longer exists." });
            var user = ctx.UserId();
            var member = await db.Members.FindAsync(course.Id, user);
            if (member is null)
            {
                member = new CourseMember { CourseId = course.Id, UserId = user, Role = CourseRole.Member, JoinedAt = now };
                db.Members.Add(member);
                invite.Uses += 1;
                try { await db.SaveChangesAsync(); }
                catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
                {
                    db.ChangeTracker.Clear();
                    member = await db.Members.AsNoTracking().FirstAsync(m => m.CourseId == course.Id && m.UserId == user);
                }
            }
            return Results.Ok(await ToDto(db, course, member.Role));
        });

        api.MapGet("/courses/{courseId:guid}/members", async (HttpContext ctx, LibraryDbContext db, Guid courseId) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var rows = await (from m in db.Members.Where(m => m.CourseId == courseId)
                              join p in db.People on m.UserId equals p.UserId into named
                              from p in named.DefaultIfEmpty()
                              orderby m.JoinedAt
                              select new MemberDto(m.UserId, p == null ? null : p.DisplayName, m.Role, m.JoinedAt)).ToListAsync();
            return Results.Ok(rows);
        });

        api.MapDelete("/courses/{courseId:guid}/members/{userId:guid}", async (HttpContext ctx, LibraryDbContext db, Guid courseId, Guid userId) =>
        {
            var (_, role, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var self = ctx.UserId() == userId;
            if (!self && role != CourseRole.Owner) return Results.StatusCode(StatusCodes.Status403Forbidden);
            var member = await db.Members.FindAsync(courseId, userId);
            if (member is null) return Results.NotFound(new { message = "Not a member." });
            if (member.Role == CourseRole.Owner) return Results.BadRequest(new { message = "The owner cannot leave the course." });
            db.Members.Remove(member);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        api.MapGet("/courses/{courseId:guid}/topics", async (HttpContext ctx, LibraryDbContext db, Guid courseId) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            return fail ?? Results.Ok(await TopicsOf(db, courseId));
        });

        api.MapPut("/courses/{courseId:guid}/topics", async (HttpContext ctx, LibraryDbContext db, Guid courseId, TopicDraft[] drafts) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            await UpsertTopics(db, courseId, drafts);
            await db.SaveChangesAsync();
            return Results.Ok(await TopicsOf(db, courseId));
        });

        api.MapGet("/courses/{courseId:guid}/items", async (HttpContext ctx, LibraryDbContext db, Guid courseId, string? topic) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var q = from i in db.Items.Where(i => i.CourseId == courseId)
                    join t in db.Topics on i.TopicId equals t.Id
                    where topic == null || t.Slug == topic
                    orderby t.Order, i.Key
                    select new { i, t.Slug };
            var rows = await q.ToListAsync();
            return Results.Ok(rows.Select(r => ToDto(r.i, r.Slug)).ToList());
        });

        api.MapPost("/courses/{courseId:guid}/items", async (HttpContext ctx, LibraryDbContext db, Guid courseId, ItemDraft[] drafts) =>
        {
            if (drafts.Length > MaxItemsPerRequest) return Results.BadRequest(new { message = $"At most {MaxItemsPerRequest:N0} items per request. Nothing was saved." });
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var (created, rejected) = await AddItems(db, courseId, drafts);
            if (rejected.Length > 0) return Results.BadRequest(new { message = "Some items failed validation. Nothing was saved.", rejected });
            await db.SaveChangesAsync();
            return Results.Created($"/v1/courses/{courseId}/items", new ItemsCreated(created.Length, created));
        });

        api.MapPost("/courses/{courseId:guid}/items/batch", async (HttpContext ctx, LibraryDbContext db, Guid courseId, ItemBatch batch) =>
        {
            if (batch.Items.Length > MaxItemsPerRequest) return Results.BadRequest(new { message = $"At most {MaxItemsPerRequest:N0} items per request. Nothing was saved." });
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            await using var tx = await db.Database.BeginTransactionAsync();
            await UpsertTopics(db, courseId, batch.Topics ?? []);
            await db.SaveChangesAsync();
            var (created, rejected) = await AddItems(db, courseId, batch.Items);
            if (rejected.Length > 0)
            {
                await tx.RollbackAsync();
                return Results.BadRequest(new { message = "Some items failed validation. Nothing was saved.", rejected });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Created($"/v1/courses/{courseId}/items", new ItemsCreated(created.Length, created));
        });

        api.MapGet("/courses/{courseId:guid}/notes", async (HttpContext ctx, LibraryDbContext db, Guid courseId, string? topic) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var q = from n in db.Notes.Where(n => n.CourseId == courseId)
                    join t in db.Topics on n.TopicId equals t.Id
                    where topic == null || t.Slug == topic
                    orderby t.Order
                    select new NoteDto(n.Id, n.TopicId, n.Title, n.Html, n.Source);
            return Results.Ok(await q.ToListAsync());
        });

        api.MapPost("/courses/{courseId:guid}/import", async (HttpContext ctx, LibraryDbContext db, Guid courseId, LegacyBundle bundle) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;

            await UpsertTopics(db, courseId, bundle.Topics);
            await db.SaveChangesAsync();
            var topics = await db.Topics.Where(t => t.CourseId == courseId).ToDictionaryAsync(t => t.Slug, t => t.Id);

            var notes = 0;
            foreach (var n in bundle.Notes ?? [])
            {
                if (!topics.TryGetValue(n.Topic, out var topicId)) continue;
                var existing = await db.Notes.FirstOrDefaultAsync(x => x.CourseId == courseId && x.TopicId == topicId && x.Title == n.Title);
                if (existing is null) db.Notes.Add(new Note { Id = Guid.NewGuid(), CourseId = courseId, TopicId = topicId, Title = n.Title, Html = n.Html ?? "", Source = n.Source ?? "" });
                else { existing.Html = n.Html ?? ""; existing.Source = n.Source ?? ""; }
                notes++;
            }

            var (created, rejected) = await AddItems(db, courseId, bundle.Items, skipExisting: true);
            await db.SaveChangesAsync();
            return Results.Ok(new ImportResult(bundle.Topics.Length, notes, created.Length, rejected));
        });

        api.MapPost("/courses/{courseId:guid}/import/anki", async (HttpContext ctx, LibraryDbContext db, Guid courseId, CancellationToken ct) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            if (!ctx.Request.HasFormContentType) return Results.BadRequest(new { message = "Send multipart/form-data with a 'file' part." });
            var upload = (await ctx.Request.ReadFormAsync(ct)).Files.GetFile("file");
            if (upload is null || upload.Length == 0) return Results.BadRequest(new { message = "Send multipart/form-data with a 'file' part." });

            AnkiPackage.Parsed parsed;
            try
            {
                await using var stream = upload.OpenReadStream();
                parsed = AnkiPackage.Parse(stream);
            }
            catch (Exception ex) when (ex is InvalidDataException or Microsoft.Data.Sqlite.SqliteException or JsonException)
            {
                return Results.BadRequest(new { message = $"Could not read that Anki package: {ex.Message}" });
            }

            var decks = parsed.Topics.Length;
            parsed = await ReuseTopicsByName(db, courseId, parsed);
            await UpsertTopics(db, courseId, parsed.Topics);
            await db.SaveChangesAsync(ct);
            var (created, rejected) = await AddItems(db, courseId, parsed.Items, skipExisting: true);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ImportResult(decks, 0, created.Length, rejected));
        });

        api.MapGet("/courses/{courseId:guid}/export/anki", async (HttpContext ctx, LibraryDbContext db, IConfiguration config, Guid courseId, CancellationToken ct) =>
        {
            var (course, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var topics = await db.Topics.Where(t => t.CourseId == courseId).ToListAsync(ct);
            var items = await db.Items.Where(i => i.CourseId == courseId).ToListAsync(ct);
            var bytes = AnkiExport.Write(config["App:Name"] is { Length: > 0 } brand ? brand : "Ayence", course!.Name, topics, items);
            var name = string.Concat(course.Name.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_')).Trim();
            return Results.File(bytes, "application/octet-stream", $"{(name.Length == 0 ? "ayence" : name)}.apkg");
        });

        api.MapPost("/courses/{courseId:guid}/republish", async (HttpContext ctx, LibraryDbContext db, Guid courseId) =>
        {
            var (_, _, fail) = await Authorize(ctx, db, courseId);
            if (fail is not null) return fail;
            var items = await db.Items.Where(i => i.CourseId == courseId).OrderBy(i => i.Key).ToListAsync();
            foreach (var batch in items.Chunk(500)) Announce(db, courseId, batch);
            await db.SaveChangesAsync();
            return Results.Ok(new { items = items.Count, events = (items.Count + 499) / 500 });
        });

        api.MapGet("/items/{itemId:guid}", async (HttpContext ctx, LibraryDbContext db, Guid itemId) =>
        {
            var item = await db.Items.FindAsync(itemId);
            if (item is null) return Results.NotFound();
            var (_, _, fail) = await Authorize(ctx, db, item.CourseId);
            if (fail is not null) return fail;
            var slug = await db.Topics.Where(t => t.Id == item.TopicId).Select(t => t.Slug).FirstAsync();
            return Results.Ok(ToDto(item, slug));
        });

        api.MapPatch("/items/{itemId:guid}", async (HttpContext ctx, LibraryDbContext db, Guid itemId, ItemPatch body) =>
        {
            var item = await db.Items.FindAsync(itemId);
            if (item is null) return Results.NotFound();
            var (_, _, fail) = await Authorize(ctx, db, item.CourseId);
            if (fail is not null) return fail;
            var topics = await db.Topics.Where(t => t.CourseId == item.CourseId).ToDictionaryAsync(t => t.Slug, t => t.Id);
            var slug = body.Topic ?? topics.First(t => t.Value == item.TopicId).Key;
            var draft = JsonSerializer.Deserialize<ItemDraft>(item.Payload, PayloadJson)!;
            static string? Text(string? given, string? current) => given is null ? current : string.IsNullOrWhiteSpace(given) ? null : given.Trim();
            var merged = draft with
            {
                Key = item.Key, Type = item.Type.ToString().ToLowerInvariant(), Topic = slug, Source = Text(body.Source, item.Source),
                Front = Text(body.Front, draft.Front), Back = Text(body.Back, draft.Back), Extra = Text(body.Extra, draft.Extra), Text = Text(body.Text, draft.Text),
            };
            var errors = ItemValidator.Validate(merged, topics.Keys.ToHashSet());
            if (errors.Count > 0) return Results.BadRequest(new { message = "The item is not valid.", errors });
            item.TopicId = topics[slug]; item.Source = merged.Source!; item.Version++;
            item.Payload = JsonSerializer.Serialize(merged with { Tags = null, Source = null, Verify = null }, PayloadJson);
            Announce(db, item.CourseId, [item]);
            await db.SaveChangesAsync();
            return Results.Ok(ToDto(item, slug));
        });

        api.MapDelete("/items/{itemId:guid}", async (HttpContext ctx, LibraryDbContext db, Guid itemId) =>
        {
            var item = await db.Items.FindAsync(itemId);
            if (item is null) return Results.NotFound();
            var (_, _, fail) = await Authorize(ctx, db, item.CourseId);
            if (fail is not null) return fail;
            db.Items.Remove(item);
            db.Enqueue(new ItemsRemoved(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(item.CourseId), [new ItemId(item.Id)]));
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        api.MapGet("/topics", async (HttpContext ctx, LibraryDbContext db) =>
        {
            var user = ctx.UserId();
            var courseIds = await db.Members.Where(m => m.UserId == user).Select(m => m.CourseId).ToListAsync();
            var all = new List<TopicDto>();
            foreach (var id in courseIds) all.AddRange(await TopicsOf(db, id));
            return Results.Ok(all);
        });

        api.MapGet("/topics/{topicId:guid}/items", async (HttpContext ctx, LibraryDbContext db, Guid topicId) =>
        {
            var topic = await db.Topics.FindAsync(topicId);
            if (topic is null) return Results.NotFound();
            var (_, _, fail) = await Authorize(ctx, db, topic.CourseId);
            if (fail is not null) return fail;
            var items = await db.Items.Where(i => i.TopicId == topicId).OrderBy(i => i.Key).ToListAsync();
            return Results.Ok(items.Select(i => ToDto(i, topic.Slug)).ToList());
        });
    }

    private static string NewCode()
    {
        const string alphabet = "abcdefghjkmnpqrstuvwxyz23456789";
        var chars = new char[20];
        for (var i = 0; i < chars.Length; i++) chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        return new string(chars);
    }

    internal static async Task<(Course? course, CourseRole? role, IResult? fail)> Authorize(HttpContext ctx, LibraryDbContext db, Guid courseId)
    {
        var course = await db.Courses.FindAsync(courseId);
        if (course is null) return (null, null, Results.NotFound(new { message = $"No course '{courseId}'." }));
        var member = await db.Members.FindAsync(courseId, ctx.UserId());
        if (member is null) return (null, null, Results.StatusCode(StatusCodes.Status403Forbidden));
        return (course, member.Role, null);
    }

    private static async Task<(Course? course, IResult? fail)> AuthorizeOwner(HttpContext ctx, LibraryDbContext db, Guid courseId)
    {
        var (course, role, fail) = await Authorize(ctx, db, courseId);
        if (fail is not null) return (null, fail);
        return role == CourseRole.Owner ? (course, null) : (null, Results.StatusCode(StatusCodes.Status403Forbidden));
    }

    private static async Task<CourseDto> ToDto(LibraryDbContext db, Course c, CourseRole role) => ToDto(c, role,
        await db.Topics.CountAsync(t => t.CourseId == c.Id),
        await db.Items.CountAsync(i => i.CourseId == c.Id));

    private static CourseDto ToDto(Course c, CourseRole role, int topics, int items) => new(
        c.Id, c.Name, c.Subject, c.Curriculum, c.Units, c.ExamStyle, c.Language, c.Visibility, role, topics, items, c.CreatedAt, c.Code, c.ExamOn);

    private static async Task<List<TopicDto>> TopicsOf(LibraryDbContext db, Guid courseId)
    {
        var counts = await db.Items.Where(i => i.CourseId == courseId)
            .GroupBy(i => i.TopicId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var topics = await db.Topics.Where(t => t.CourseId == courseId).OrderBy(t => t.Order).ThenBy(t => t.Name).ToListAsync();
        return topics.Select(t => new TopicDto(t.Id, t.CourseId, t.Slug, t.Name, t.Blurb, t.Order, counts.GetValueOrDefault(t.Id))).ToList();
    }

    private static async Task<AnkiPackage.Parsed> ReuseTopicsByName(LibraryDbContext db, Guid courseId, AnkiPackage.Parsed parsed)
    {
        static string Key(string name) => string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        var existing = (await db.Topics.Where(t => t.CourseId == courseId).Select(t => new { t.Slug, t.Name }).ToListAsync())
            .GroupBy(t => Key(t.Name)).ToDictionary(g => g.Key, g => g.First().Slug);
        var renamed = parsed.Topics.Where(t => existing.ContainsKey(Key(t.Name))).ToDictionary(t => t.Slug, t => existing[Key(t.Name)]);
        if (renamed.Count == 0) return parsed;
        return new AnkiPackage.Parsed(
            parsed.Topics.Where(t => !renamed.ContainsKey(t.Slug)).ToArray(),
            parsed.Items.Select(i => renamed.TryGetValue(i.Topic, out var slug) ? i with { Topic = slug } : i).ToArray());
    }

    private static async Task UpsertTopics(LibraryDbContext db, Guid courseId, TopicDraft[] drafts)
    {
        var existing = await db.Topics.Where(t => t.CourseId == courseId).ToDictionaryAsync(t => t.Slug);
        var next = existing.Count == 0 ? 0 : existing.Values.Max(t => t.Order);
        foreach (var d in drafts)
        {
            if (string.IsNullOrWhiteSpace(d.Slug) || string.IsNullOrWhiteSpace(d.Name)) continue;
            if (existing.TryGetValue(d.Slug, out var t))
            {
                t.Name = d.Name; t.Blurb = d.Blurb ?? t.Blurb; t.Order = d.Order ?? t.Order;
            }
            else
            {
                t = new Topic { Id = Guid.NewGuid(), CourseId = courseId, Slug = d.Slug, Name = d.Name, Blurb = d.Blurb ?? "", Order = d.Order ?? ++next };
                db.Topics.Add(t);
                existing[d.Slug] = t;
            }
        }
    }

    private static async Task<(Guid[] created, ValidationFailure[] rejected)> AddItems(LibraryDbContext db, Guid courseId, ItemDraft[] drafts, bool skipExisting = false)
    {
        var topics = await db.Topics.Where(t => t.CourseId == courseId).ToDictionaryAsync(t => t.Slug, t => t.Id);
        var existingKeys = (await db.Items.Where(i => i.CourseId == courseId).Select(i => i.Key).ToListAsync()).ToHashSet();
        var slugs = topics.Keys.ToHashSet();

        var rejected = new List<ValidationFailure>();
        var toAdd = new List<Item>();
        var seen = new HashSet<string>();
        var now = DateTimeOffset.UtcNow;

        for (var i = 0; i < drafts.Length; i++)
        {
            var d = drafts[i];
            var errors = ItemValidator.Validate(d, slugs).ToList();
            if (!string.IsNullOrWhiteSpace(d.Key) && !seen.Add(d.Key)) errors.Add("duplicate id in this request");
            if (!string.IsNullOrWhiteSpace(d.Key) && existingKeys.Contains(d.Key))
            {
                if (skipExisting) continue;
                errors.Add("an item with this id already exists in the course");
            }
            if (errors.Count > 0) { rejected.Add(new ValidationFailure(i, d.Key, errors)); continue; }

            ItemValidator.TryParseType(d.Type, out var type);
            toAdd.Add(new Item
            {
                Id = Guid.NewGuid(), CourseId = courseId, TopicId = topics[d.Topic], Key = d.Key, Type = type,
                TagsJson = JsonSerializer.Serialize(d.Tags ?? []), Source = d.Source!, Verify = d.Verify ?? false,
                Payload = JsonSerializer.Serialize(d with { Tags = null, Source = null, Verify = null }, PayloadJson),
                CreatedAt = now,
            });
        }

        if (rejected.Count > 0 && !skipExisting) return ([], rejected.ToArray());
        db.Items.AddRange(toAdd);
        Announce(db, courseId, toAdd);
        return (toAdd.Select(x => x.Id).ToArray(), rejected.ToArray());
    }

    private static void Announce(LibraryDbContext db, Guid courseId, IEnumerable<Item> items)
    {
        var summaries = items
            .Select(i => new ItemSummary(new ItemId(i.Id), new TopicId(i.TopicId), i.Type.ToString().ToLowerInvariant(), Stems.Of(i.Type, i.Payload)))
            .ToList();
        if (summaries.Count == 0) return;
        db.Enqueue(new ItemsPublished(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(courseId), summaries));
    }

    private static ItemDto ToDto(Item i, string slug) => new(
        i.Id, i.CourseId, i.TopicId, slug, i.Key, i.Type.ToString().ToLowerInvariant(),
        JsonSerializer.Deserialize<string[]>(i.TagsJson) ?? [], i.Source, i.Verify, i.OriginItemId, i.OriginCourseId, i.Version,
        JsonSerializer.Deserialize<JsonElement>(i.Payload));
}
