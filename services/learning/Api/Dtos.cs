namespace Ayence.Learning.Api;

public sealed record Summary(int DueCount, int NewCount, int ReviewedToday, int StreakDays, int TotalItems, int SolidItems, int TotalReviews, int LongestStreakDays,
    int OverdueCount = 0, int LearningItems = 0, int AlmostItems = 0);

public sealed record StreakDto(int Days, int Best, bool KeptToday, int DueLeftToday, int Reserves, int MaxReserves, string ReserveRefillOn,
    int WeeklyTarget, int KeptThisWeek, int RestDaysLeft, string? LastCovered, string? PausedFrom, string? PausedUntil, bool Paused);

public sealed record StreakPatch(int? WeeklyTarget, string? PausedFrom, string? PausedUntil, bool ClearPause = false);

public sealed record SettingsDto(double RequestedRetention, int DailyTargetMinutes, int NewPerDay);

public sealed record QueueEntry(Guid ItemId, Guid CourseId, Guid TopicId, string Type, string Stem, bool IsNew, DateTimeOffset? Due, double? Recall = null);

public sealed record Intervals(int Again, int Hard, int Good, int Easy);

public sealed record ReviewRequest(Guid ItemId, int Grade, bool? Correct, int? ElapsedMs = null);

public sealed record ReviewResult(Guid ItemId, double Stability, double Difficulty, DateTimeOffset Due, int IntervalDays, int Reps, int Lapses);

public sealed record TopicMastery(Guid TopicId, double Mastery, int ItemCount, int DueCount, int SeenCount, DateTimeOffset? LastReviewedAt);

public sealed record StartExam(Guid CourseId, int Questions);

public sealed record ExamStarted(Guid Id, Guid CourseId, Guid[] ItemIds, DateTimeOffset StartedAt);

public sealed record ExamAnswer(Guid ItemId, bool Correct);

public sealed record SubmitExam(ExamAnswer[] Answers);

public sealed record ExamResult(Guid Id, Guid CourseId, int Questions, int Score, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt);

public sealed record DayHistory(string Day, int Reviews, int Correct, int Marked, int Seconds);

public sealed record CourseOverview(Guid CourseId, int ItemCount, int SeenCount, int DueCount, double Mastery);

public sealed record DayForecast(string Day, int Due);
