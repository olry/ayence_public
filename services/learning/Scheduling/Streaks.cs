using Ayence.Learning.Domain;
using Ayence.Learning.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Learning.Scheduling;

public static class Streaks
{
    public const int MaxReserves = 2;
    public const int RefillDays = 14;
    public const int DefaultWeeklyTarget = 5;

    public static DateOnly WeekStartOf(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    public static async Task<T> SaveRacing<T>(LearningDbContext db, Func<Task<T>> work, CancellationToken ct)
    {
        var result = await work();
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            result = await work();
            await db.SaveChangesAsync(ct);
        }
        return result;
    }

    public static async Task<StreakState> Load(LearningDbContext db, Guid user, DateOnly today, CancellationToken ct)
    {
        var s = await db.Streaks.FindAsync([user], ct);
        if (s is not null) return s;
        var days = await db.Reviews.Where(r => r.UserId == user).Select(r => r.Day).Distinct().ToListAsync(ct);
        s = new StreakState
        {
            UserId = user, Reserves = MaxReserves, ReserveRefillOn = today.AddDays(RefillDays),
            LastReconciled = today.AddDays(-1), WeekStart = WeekStartOf(today), WeeklyTarget = DefaultWeeklyTarget, UpdatedAt = DateTimeOffset.UtcNow,
            Current = Queue.Streak(days, today.AddDays(-1)), Best = Queue.LongestStreak(days),
        };
        db.Streaks.Add(s);
        return s;
    }

    public static async Task<DayLedger> Touch(LearningDbContext db, Guid user, DateOnly today, DateTimeOffset now, CancellationToken ct)
    {
        var reviews = await db.Reviews.CountAsync(r => r.UserId == user && r.Day == today, ct);
        var dueLeft = await db.States.CountAsync(s => s.UserId == user && s.Due <= now, ct);
        var row = await db.Days.FindAsync([user, today], ct);
        if (row is null) { row = new DayLedger { UserId = user, Day = today }; db.Days.Add(row); }
        row.Reviews = reviews; row.DueLeft = dueLeft; row.Kept = reviews > 0 && dueLeft == 0; row.UpdatedAt = now;
        return row;
    }

    public static async Task Reconcile(LearningDbContext db, StreakState s, DateOnly today, CancellationToken ct)
    {
        var yesterday = today.AddDays(-1);
        for (var d = s.LastReconciled.AddDays(1); d <= yesterday; d = d.AddDays(1))
        {
            var ws = WeekStartOf(d);
            if (ws != s.WeekStart) { s.WeekStart = ws; s.RestUsed = 0; }

            var row = await db.Days.FindAsync([s.UserId, d], ct);
            if (row is null)
            {
                var end = UtcDay.StartOf(d.AddDays(1));
                var reviews = await db.Reviews.CountAsync(r => r.UserId == s.UserId && r.Day == d, ct);
                var hanging = await db.States.CountAsync(x => x.UserId == s.UserId && x.Due < end, ct);
                row = new DayLedger { UserId = s.UserId, Day = d, Reviews = reviews, DueLeft = hanging, Kept = reviews > 0 && hanging == 0 };
                db.Days.Add(row);
            }

            if (IsPaused(s, d)) row.Outcome = Outcome.Paused;
            else if (row.Kept) { s.Current++; s.Best = Math.Max(s.Best, s.Current); row.Outcome = Outcome.Kept; }
            else if (row.Reviews == 0 && row.DueLeft == 0) row.Outcome = Outcome.Free;
            else if (s.RestUsed < 7 - s.WeeklyTarget) { s.RestUsed++; row.Outcome = Outcome.Rest; }
            else if (s.Reserves > 0) { s.Reserves--; s.LastCovered = d; row.Outcome = Outcome.Reserve; }
            else { s.Current = 0; row.Outcome = Outcome.Missed; }
            row.UpdatedAt = DateTimeOffset.UtcNow;
        }
        s.LastReconciled = yesterday;

        while (s.ReserveRefillOn <= today)
        {
            s.Reserves = Math.Min(MaxReserves, s.Reserves + 1);
            s.ReserveRefillOn = s.ReserveRefillOn.AddDays(RefillDays);
        }
        if (WeekStartOf(today) != s.WeekStart) { s.WeekStart = WeekStartOf(today); s.RestUsed = 0; }
        s.UpdatedAt = DateTimeOffset.UtcNow;
    }

    public static async Task<(StreakState State, DayLedger Today)> Refresh(LearningDbContext db, Guid user, DateOnly today, DateTimeOffset now, CancellationToken ct)
    {
        var s = await Load(db, user, today, ct);
        await Reconcile(db, s, today, ct);
        return (s, await Touch(db, user, today, now, ct));
    }

    public static int Days(StreakState s, DayLedger? today) => s.Current + (today?.Kept == true ? 1 : 0);

    public static bool IsPaused(StreakState s, DateOnly today) =>
        s.PausedFrom is not null && s.PausedUntil is not null && today >= s.PausedFrom && today <= s.PausedUntil;
}

public static class UtcDay
{
    public static DateOnly Of(DateTimeOffset t) => DateOnly.FromDateTime(t.UtcDateTime);
    public static DateTimeOffset StartOf(DateOnly d) => new(d.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}

public static class Outcome
{
    public const string Kept = "kept", Free = "free", Rest = "rest", Reserve = "reserve", Missed = "missed", Paused = "paused";
}
