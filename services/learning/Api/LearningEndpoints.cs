using System.Text.Json;
using Ayence.Learning.Domain;
using Ayence.Learning.Persistence;
using Ayence.Learning.Scheduling;
using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Learning.Api;

public sealed record SchedulerOptions
{
    public double RequestedRetention { get; init; } = 0.9;
    public int MaximumInterval { get; init; } = 365;
    public int NewPerDay { get; init; } = 25;
    public int MaxReviewsPerDay { get; init; } = 200;
}

public static class LearningEndpoints
{
    public static void MapLearningApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1");

        api.MapGet("/summary", async (HttpContext ctx, LearningDbContext db, Courses courses, LearningCache cache, SchedulerOptions opt, Guid? course, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var courseIds = await courses.For(user, course, ct);
            return Results.Ok(await cache.ReadAsync("summary", user, course, courseIds, async () =>
            {
                var now = DateTimeOffset.UtcNow;
                var today = UtcDay.Of(now);
                var startOfToday = UtcDay.StartOf(today);

                var total = await db.Items.CountAsync(i => courseIds.Contains(i.CourseId), ct);
                var states = await db.States.Where(s => s.UserId == user && courseIds.Contains(s.CourseId))
                    .GroupBy(_ => 1)
                    .Select(g => new
                    {
                        Seen = g.Count(), Due = g.Count(s => s.Due <= now), Overdue = g.Count(s => s.Due < startOfToday),
                        Learning = g.Count(s => s.Stability < LearningDays), Almost = g.Count(s => s.Stability >= LearningDays && s.Stability < SolidDays), Solid = g.Count(s => s.Stability >= SolidDays),
                    })
                    .FirstOrDefaultAsync(ct);
                var reviews = await db.Reviews.Where(r => r.UserId == user && r.Day == today)
                    .GroupBy(_ => 1)
                    .Select(g => new { Count = g.Count(), New = g.Count(r => r.WasNew) })
                    .FirstOrDefaultAsync(ct);
                var days = await db.Reviews.Where(r => r.UserId == user).Select(r => r.Day).Distinct().ToListAsync(ct);
                var totalReviews = await db.Reviews.CountAsync(r => r.UserId == user, ct);
                var settings = await SettingsFor(db, user, opt, ct);
                var (streak, todayRow) = await Streaks.SaveRacing(db, () => Streaks.Refresh(db, user, today, now, ct), ct);

                var unseen = total - (states?.Seen ?? 0);
                var newBudget = Math.Max(0, settings.NewPerDay - (reviews?.New ?? 0));
                return new Summary(
                    DueCount: states?.Due ?? 0,
                    NewCount: Math.Min(unseen, newBudget),
                    ReviewedToday: reviews?.Count ?? 0,
                    StreakDays: Streaks.Days(streak, todayRow),
                    TotalItems: total,
                    SolidItems: states?.Solid ?? 0,
                    TotalReviews: totalReviews,
                    LongestStreakDays: Math.Max(streak.Best, Scheduling.Queue.LongestStreak(days)),
                    OverdueCount: states?.Overdue ?? 0,
                    LearningItems: states?.Learning ?? 0,
                    AlmostItems: states?.Almost ?? 0);
            }));
        });

        api.MapGet("/queue", async (HttpContext ctx, LearningDbContext db, Courses courses, SchedulerOptions opt, Guid? course, Guid? topic, int? limit, bool? overdue, bool? withNew, string? state, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var courseIds = await courses.For(user, course, ct);
            var now = DateTimeOffset.UtcNow;
            var today = UtcDay.Of(now);
            var cap = Math.Clamp(limit ?? opt.MaxReviewsPerDay, 1, 1000);
            var mine = db.States.Where(s => s.UserId == user && courseIds.Contains(s.CourseId));

            async Task<List<QueueEntry>> Seen(IQueryable<ItemState> states)
            {
                var rows = await (from s in states
                                  join i in db.Items on s.ItemId equals i.ItemId
                                  where topic == null || i.TopicId == topic
                                  orderby s.Due
                                  select new { i.ItemId, i.CourseId, i.TopicId, i.Type, i.Stem, s.Due, s.Stability, s.LastReview })
                    .Take(cap).ToListAsync(ct);
                return rows.Select(x => new QueueEntry(x.ItemId, x.CourseId, x.TopicId, x.Type, x.Stem, false, x.Due, Recall(x.Stability, x.LastReview, now))).ToList();
            }

            if (state == "overdue") overdue = true;
            if (state == "due") withNew = false;
            if (state is "learning" or "almost" or "known")
            {
                var (lo, hi) = state switch { "learning" => (0.0, LearningDays), "almost" => (LearningDays, SolidDays), _ => (SolidDays, double.MaxValue) };
                return Results.Ok(await Seen(mine.Where(s => s.Stability >= lo && s.Stability < hi)));
            }
            if (overdue == true)
            {
                var startOfToday = UtcDay.StartOf(today);
                return Results.Ok(await Seen(mine.Where(s => s.Due < startOfToday)));
            }

            var newToday = await db.Reviews.CountAsync(r => r.UserId == user && r.Day == today && r.WasNew, ct);
            var settings = await SettingsFor(db, user, opt, ct);
            var newBudget = withNew == false ? 0 : Math.Max(0, settings.NewPerDay - newToday);
            if (state == "new") newBudget = Math.Max(newBudget, Math.Min(cap, settings.NewPerDay));

            var due = state == "new" ? [] : await Seen(mine.Where(s => s.Due <= now));
            var fresh = newBudget == 0 ? [] : await db.Items
                .Where(i => courseIds.Contains(i.CourseId) && (topic == null || i.TopicId == topic) && !db.States.Any(s => s.UserId == user && s.ItemId == i.ItemId))
                .OrderBy(_ => EF.Functions.Random()).Take(newBudget)
                .Select(i => new QueueEntry(i.ItemId, i.CourseId, i.TopicId, i.Type, i.Stem, true, null, null))
                .ToListAsync(ct);

            var queue = Scheduling.Queue.Interleave(due.Concat(fresh).OrderBy(_ => Random.Shared.Next()), e => e.TopicId)
                                        .Take(cap).ToList();
            return Results.Ok(queue);
        });

        api.MapGet("/items/{itemId:guid}/intervals", async (HttpContext ctx, LearningDbContext db, SchedulerOptions opt, Guid itemId, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var state = await db.States.FindAsync([user, itemId], ct);
            var fsrs = await FsrsFor(db, user, opt, ct);
            var p = fsrs.Preview(ToCard(state), DateTimeOffset.UtcNow);
            return Results.Ok(new Intervals(p[Grade.Again], p[Grade.Hard], p[Grade.Good], p[Grade.Easy]));
        });

        api.MapPost("/reviews", async (HttpContext ctx, LearningDbContext db, Courses courses, SchedulerOptions opt, LearningCache cache, ReviewRequest body, CancellationToken ct) =>
        {
            if (body.Grade is < 1 or > 4) return Results.BadRequest(new { message = "Grade must be 1 (Again) to 4 (Easy)." });
            var user = ctx.UserId();
            var fsrs = await FsrsFor(db, user, opt, ct);
            var item = await db.Items.FindAsync([body.ItemId], ct);
            if (item is null || !await courses.IsMember(user, item.CourseId, ct)) return Results.NotFound(new { message = "Unknown item." });

            var now = DateTimeOffset.UtcNow;
            var today = UtcDay.Of(now);
            var state = await db.States.FindAsync([user, body.ItemId], ct);
            var wasNew = state is null;
            var outcome = fsrs.Review(ToCard(state), (Grade)body.Grade, now);

            if (state is null)
            {
                state = new ItemState { UserId = user, ItemId = body.ItemId, CourseId = item.CourseId };
                db.States.Add(state);
            }
            state.Stability = outcome.State.Stability; state.Difficulty = outcome.State.Difficulty;
            state.Due = outcome.State.Due; state.LastReview = outcome.State.LastReview;
            state.Reps = outcome.State.Reps; state.Lapses = outcome.State.Lapses;

            db.Reviews.Add(new ReviewLog
            {
                UserId = user, ItemId = body.ItemId, CourseId = item.CourseId, Grade = body.Grade, Correct = body.Correct,
                WasNew = wasNew, IntervalDays = outcome.IntervalDays, At = now, Day = today,
                Seconds = Math.Clamp((body.ElapsedMs ?? 0) / 1000, 0, MaxReviewSeconds),
            });
            db.Enqueue(new ReviewRecorded(Guid.NewGuid(), now, new UserId(user), new ItemId(body.ItemId), body.Grade, body.Correct));
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException e) when (wasNew && e.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
            {
                db.ChangeTracker.Clear();
                var won = await db.States.AsNoTracking().FirstAsync(s => s.UserId == user && s.ItemId == body.ItemId, ct);
                return Results.Ok(new ReviewResult(body.ItemId, won.Stability, won.Difficulty, won.Due, (int)Math.Round((won.Due - now).TotalDays), won.Reps, won.Lapses));
            }
            await Streaks.SaveRacing(db, () => Streaks.Touch(db, user, today, now, ct), ct);
            await cache.BumpUserAsync(user);
            return Results.Ok(new ReviewResult(body.ItemId, state.Stability, state.Difficulty, state.Due, outcome.IntervalDays, state.Reps, state.Lapses));
        });

        api.MapGet("/history", async (HttpContext ctx, LearningDbContext db, Guid? course, int? days, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var span = Math.Clamp(days ?? 14, 1, 365);
            var from = UtcDay.Of(DateTimeOffset.UtcNow).AddDays(-(span - 1));
            var rows = await db.Reviews.Where(r => r.UserId == user && r.Day >= from && (course == null || r.CourseId == course)).ToListAsync(ct);
            var byDay = rows.ToLookup(r => r.Day);
            return Results.Ok(Enumerable.Range(0, span).Select(i => from.AddDays(i)).Select(d =>
            {
                var list = byDay[d].ToList();
                return new DayHistory(d.ToString("yyyy-MM-dd"), list.Count, list.Count(r => r.Correct == true), list.Count(r => r.Correct != null), list.Sum(r => r.Seconds));
            }).ToList());
        });

        api.MapGet("/forecast", async (HttpContext ctx, LearningDbContext db, Courses courses, LearningCache cache, Guid? course, int? days, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var courseIds = await courses.For(user, course, ct);
            var span = Math.Clamp(days ?? 14, 1, 60);
            return Results.Ok(await cache.ReadAsync($"forecast{span}", user, course, courseIds, async () =>
            {
                var now = DateTimeOffset.UtcNow;
                var today = UtcDay.Of(now);
                var end = UtcDay.StartOf(today.AddDays(span));
                var dues = await db.States.Where(s => s.UserId == user && courseIds.Contains(s.CourseId) && s.Due < end).Select(s => s.Due).ToListAsync(ct);
                return Enumerable.Range(0, span).Select(i => today.AddDays(i)).Select(d =>
                {
                    var count = d == today
                        ? dues.Count(due => due <= now)
                        : dues.Count(due => due > now && UtcDay.Of(due) == d);
                    return new DayForecast(d.ToString("yyyy-MM-dd"), count);
                }).ToList();
            }));
        });

        api.MapGet("/mastery", async (HttpContext ctx, LearningDbContext db, Courses courses, LearningCache cache, Guid? course, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var courseIds = await courses.For(user, course, ct);
            return Results.Ok(await cache.ReadAsync("mastery", user, course, courseIds, async () =>
            {
                var now = DateTimeOffset.UtcNow;
                var items = await db.Items.Where(i => courseIds.Contains(i.CourseId)).Select(i => new { i.ItemId, i.TopicId }).ToListAsync(ct);
                var states = await CardsByItem(db, user, courseIds, ct);
                var lastByTopic = await db.Reviews.Where(r => r.UserId == user && courseIds.Contains(r.CourseId))
                    .Join(db.Items, r => r.ItemId, i => i.ItemId, (r, i) => new { i.TopicId, r.At })
                    .GroupBy(x => x.TopicId).Select(g => new { g.Key, Last = g.Max(x => x.At) })
                    .ToDictionaryAsync(x => x.Key, x => x.Last, ct);

                return items.GroupBy(i => i.TopicId).Select(g =>
                {
                    var cards = g.Select(i => states.GetValueOrDefault(i.ItemId)).ToList();
                    return new TopicMastery(g.Key, Scheduling.Queue.Mastery(cards, now), g.Count(),
                        cards.Count(c => c is not null && c.Due <= now), cards.Count(c => c is not null),
                        lastByTopic.TryGetValue(g.Key, out var last) ? last : null);
                }).OrderBy(t => t.Mastery).ToList();
            }));
        });

        api.MapGet("/overview", async (HttpContext ctx, LearningDbContext db, Courses courses, LearningCache cache, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var courseIds = await courses.For(user, null, ct);
            return Results.Ok(await cache.ReadAsync("overview", user, null, courseIds, async () =>
            {
                var now = DateTimeOffset.UtcNow;
                var items = await db.Items.Where(i => courseIds.Contains(i.CourseId)).Select(i => new { i.ItemId, i.CourseId }).ToListAsync(ct);
                var states = await CardsByItem(db, user, courseIds, ct);
                return courseIds.Select(id =>
                {
                    var cards = items.Where(i => i.CourseId == id).Select(i => states.GetValueOrDefault(i.ItemId)).ToList();
                    return new CourseOverview(id, cards.Count, cards.Count(c => c is not null), cards.Count(c => c is not null && c.Due <= now), Scheduling.Queue.Mastery(cards, now));
                }).ToList();
            }));
        });

        api.MapGet("/streak", async (HttpContext ctx, LearningDbContext db, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var now = DateTimeOffset.UtcNow;
            var today = UtcDay.Of(now);
            var (s, row) = await Streaks.SaveRacing(db, () => Streaks.Refresh(db, user, today, now, ct), ct);
            return Results.Ok(await StreakView(db, s, row, today, ct));
        });

        api.MapPut("/streak", async (HttpContext ctx, LearningDbContext db, LearningCache cache, StreakPatch body, CancellationToken ct) =>
        {
            if (body.WeeklyTarget is < 1 or > 7) return Results.BadRequest(new { message = "The weekly target must be 1 to 7 days." });
            DateOnly? from = null, until = null;
            if (body.PausedFrom is not null || body.PausedUntil is not null)
            {
                if (!DateOnly.TryParseExact(body.PausedFrom ?? "", "yyyy-MM-dd", out var f) || !DateOnly.TryParseExact(body.PausedUntil ?? "", "yyyy-MM-dd", out var u))
                    return Results.BadRequest(new { message = "A break needs a first and a last day, as yyyy-mm-dd." });
                if (u < f) return Results.BadRequest(new { message = "The break ends before it starts." });
                if (u.DayNumber - f.DayNumber > 90) return Results.BadRequest(new { message = "A break can be at most 90 days." });
                from = f; until = u;
            }
            var user = ctx.UserId();
            var now = DateTimeOffset.UtcNow;
            var today = UtcDay.Of(now);
            var (s, row) = await Streaks.SaveRacing(db, async () =>
            {
                var (state, day) = await Streaks.Refresh(db, user, today, now, ct);
                if (body.WeeklyTarget is int target) state.WeeklyTarget = target;
                if (body.ClearPause) { state.PausedFrom = null; state.PausedUntil = null; }
                else if (from is not null) { state.PausedFrom = from; state.PausedUntil = until; }
                state.UpdatedAt = now;
                return (state, day);
            }, ct);
            await cache.BumpUserAsync(user);
            return Results.Ok(await StreakView(db, s, row, today, ct));
        });

        api.MapGet("/settings", async (HttpContext ctx, LearningDbContext db, SchedulerOptions opt, CancellationToken ct) =>
            Results.Ok(ToDto(await SettingsFor(db, ctx.UserId(), opt, ct))));

        api.MapPut("/settings", async (HttpContext ctx, LearningDbContext db, SchedulerOptions opt, LearningCache cache, SettingsDto body, CancellationToken ct) =>
        {
            if (body.RequestedRetention is < 0.7 or > 0.97) return Results.BadRequest(new { message = "Retention must be between 0.70 and 0.97." });
            if (body.DailyTargetMinutes is < 5 or > 480) return Results.BadRequest(new { message = "The daily target must be 5 to 480 minutes." });
            if (body.NewPerDay is < 0 or > 200) return Results.BadRequest(new { message = "New items a day must be 0 to 200." });
            var user = ctx.UserId();
            var row = await db.Settings.FindAsync([user], ct);
            if (row is null) { row = new UserSettings { UserId = user }; db.Settings.Add(row); }
            row.RequestedRetention = body.RequestedRetention;
            row.DailyTargetMinutes = body.DailyTargetMinutes;
            row.NewPerDay = body.NewPerDay;
            row.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            await cache.BumpUserAsync(user);
            return Results.Ok(ToDto(row));
        });

        api.MapGet("/export", async (HttpContext ctx, LearningDbContext db, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var rows = await db.Reviews.Where(r => r.UserId == user).OrderBy(r => r.At).ToListAsync(ct);
            var sb = new System.Text.StringBuilder("day,at,itemId,courseId,grade,correct,wasNew,intervalDays,seconds\n");
            static string Bool(bool? b) => b switch { true => "true", false => "false", null => "" };
            foreach (var r in rows)
                sb.Append($"{r.Day:yyyy-MM-dd},{r.At:O},{r.ItemId},{r.CourseId},{r.Grade},{Bool(r.Correct)},{Bool(r.WasNew)},{r.IntervalDays},{r.Seconds}\n");
            return Results.File(System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", "ayence-reviews.csv");
        });

        api.MapPost("/exams", async (HttpContext ctx, LearningDbContext db, Courses courses, StartExam body, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            if (!await courses.IsMember(user, body.CourseId, ct)) return Results.NotFound(new { message = "Unknown course." });
            var pool = await db.Items.Where(i => i.CourseId == body.CourseId && i.Type == "mcq").Select(i => i.ItemId).ToListAsync(ct);
            if (pool.Count == 0) return Results.BadRequest(new { message = "No exam questions in this course yet." });
            var picked = pool.OrderBy(_ => Random.Shared.Next()).Take(Math.Clamp(body.Questions, 1, pool.Count)).ToArray();
            var attempt = new ExamAttempt { Id = Guid.NewGuid(), UserId = user, CourseId = body.CourseId, ItemIdsJson = JsonSerializer.Serialize(picked), Questions = picked.Length, StartedAt = DateTimeOffset.UtcNow };
            db.Exams.Add(attempt);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/v1/exams/{attempt.Id}", new ExamStarted(attempt.Id, attempt.CourseId, picked, attempt.StartedAt));
        });

        api.MapPost("/exams/{id:guid}/submit", async (HttpContext ctx, LearningDbContext db, Guid id, SubmitExam body, CancellationToken ct) =>
        {
            var attempt = await db.Exams.FirstOrDefaultAsync(e => e.Id == id && e.UserId == ctx.UserId(), ct);
            if (attempt is null) return Results.NotFound();
            if (attempt.FinishedAt is not null) return Results.Conflict(new { message = "Already submitted." });
            var asked = JsonSerializer.Deserialize<Guid[]>(attempt.ItemIdsJson) ?? [];
            attempt.Score = body.Answers.Where(a => asked.Contains(a.ItemId) && a.Correct).Select(a => a.ItemId).Distinct().Count();
            attempt.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ExamResult(attempt.Id, attempt.CourseId, attempt.Questions, attempt.Score.Value, attempt.StartedAt, attempt.FinishedAt));
        });

        api.MapGet("/exams", async (HttpContext ctx, LearningDbContext db, Guid? course, CancellationToken ct) =>
        {
            var user = ctx.UserId();
            var rows = await db.Exams.Where(e => e.UserId == user && (course == null || e.CourseId == course) && e.FinishedAt != null).ToListAsync(ct);
            return Results.Ok(rows.OrderByDescending(e => e.StartedAt).Take(20)
                .Select(e => new ExamResult(e.Id, e.CourseId, e.Questions, e.Score ?? 0, e.StartedAt, e.FinishedAt)).ToList());
        });
    }

    private static async Task<StreakDto> StreakView(LearningDbContext db, StreakState s, DayLedger today, DateOnly day, CancellationToken ct)
    {
        var weekStart = Streaks.WeekStartOf(day);
        var keptThisWeek = await db.Days.CountAsync(x => x.UserId == s.UserId && x.Day >= weekStart && x.Day <= day && x.Kept, ct);
        var restLeft = Math.Max(0, 7 - s.WeeklyTarget - (s.WeekStart == weekStart ? s.RestUsed : 0));
        static string? D(DateOnly? x) => x?.ToString("yyyy-MM-dd");
        var days = Streaks.Days(s, today);
        return new StreakDto(days, Math.Max(s.Best, days), today.Kept, today.DueLeft, s.Reserves, Streaks.MaxReserves, s.ReserveRefillOn.ToString("yyyy-MM-dd"),
            s.WeeklyTarget, keptThisWeek, restLeft, D(s.LastCovered), D(s.PausedFrom), D(s.PausedUntil), Streaks.IsPaused(s, day));
    }

    private static async Task<UserSettings> SettingsFor(LearningDbContext db, Guid user, SchedulerOptions opt, CancellationToken ct) =>
        await db.Settings.FindAsync([user], ct) ?? new UserSettings { UserId = user, RequestedRetention = opt.RequestedRetention, NewPerDay = opt.NewPerDay };

    private static SettingsDto ToDto(UserSettings s) => new(s.RequestedRetention, s.DailyTargetMinutes, s.NewPerDay);

    private static async Task<Fsrs> FsrsFor(LearningDbContext db, Guid user, SchedulerOptions opt, CancellationToken ct) =>
        new(new FsrsParameters((await SettingsFor(db, user, opt, ct)).RequestedRetention, opt.MaximumInterval));

    private const double LearningDays = 7, SolidDays = 21;

    private const int MaxReviewSeconds = 600;

    private static double Recall(double stability, DateTimeOffset lastReview, DateTimeOffset now) =>
        Math.Round(Fsrs.Retrievability(Math.Max(0, (now - lastReview).TotalDays), stability), 3);

    private static CardState? ToCard(ItemState? s) =>
        s is null ? null : new CardState(s.Stability, s.Difficulty, s.Due, s.LastReview, s.Reps, s.Lapses);

    private static async Task<Dictionary<Guid, CardState>> CardsByItem(LearningDbContext db, Guid user, List<Guid> courseIds, CancellationToken ct) =>
        await db.States.Where(s => s.UserId == user && courseIds.Contains(s.CourseId))
            .Select(s => new { s.ItemId, Card = new CardState(s.Stability, s.Difficulty, s.Due, s.LastReview, s.Reps, s.Lapses) })
            .ToDictionaryAsync(x => x.ItemId, x => x.Card, ct);
}
