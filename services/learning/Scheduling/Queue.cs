namespace Ayence.Learning.Scheduling;

public static class Queue
{
    public static List<T> Interleave<T>(IEnumerable<T> items, Func<T, Guid> topicOf)
    {
        var buckets = items.GroupBy(topicOf).ToDictionary(g => g.Key, g => new Queue<T>(g));
        var result = new List<T>();
        Guid? last = null;
        while (buckets.Values.Any(q => q.Count > 0))
        {
            var candidates = buckets.Where(kv => kv.Value.Count > 0).OrderByDescending(kv => kv.Value.Count).ToList();
            var pick = candidates.FirstOrDefault(kv => kv.Key != last);
            if (pick.Value is null) pick = candidates[0];
            result.Add(pick.Value.Dequeue());
            last = pick.Key;
        }
        return result;
    }

    public static double Mastery(IEnumerable<CardState?> states, DateTimeOffset now)
    {
        var list = states.ToList();
        if (list.Count == 0) return 0;
        var sum = list.OfType<CardState>().Sum(s =>
            Fsrs.Retrievability(Math.Max(0, (now - s.LastReview).TotalDays), s.Stability) * Math.Min(1, s.Stability / 21));
        return sum / list.Count;
    }

    public static int LongestStreak(IEnumerable<DateOnly> reviewDays)
    {
        var days = reviewDays.ToHashSet();
        var best = 0;
        foreach (var d in days)
        {
            if (days.Contains(d.AddDays(-1))) continue;
            var n = 0;
            var cursor = d;
            while (days.Contains(cursor)) { n++; cursor = cursor.AddDays(1); }
            best = Math.Max(best, n);
        }
        return best;
    }

    public static int Streak(IEnumerable<DateOnly> reviewDays, DateOnly today)
    {
        var days = reviewDays.ToHashSet();
        if (days.Count == 0) return 0;
        var cursor = days.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (days.Contains(cursor)) { streak++; cursor = cursor.AddDays(-1); }
        return streak;
    }
}
