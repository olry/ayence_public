namespace Ayence.Learning.Domain;

public sealed class ItemState
{
    public Guid UserId { get; set; }
    public Guid ItemId { get; set; }
    public Guid CourseId { get; set; }
    public double Stability { get; set; }
    public double Difficulty { get; set; }
    public DateTimeOffset Due { get; set; }
    public DateTimeOffset LastReview { get; set; }
    public int Reps { get; set; }
    public int Lapses { get; set; }
}

public sealed class ReviewLog
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public Guid ItemId { get; set; }
    public Guid CourseId { get; set; }
    public int Grade { get; set; }
    public bool? Correct { get; set; }
    public bool WasNew { get; set; }
    public int IntervalDays { get; set; }
    public int Seconds { get; set; }
    public DateTimeOffset At { get; set; }
    public DateOnly Day { get; set; }
}

public sealed class ExamAttempt
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CourseId { get; set; }
    public string ItemIdsJson { get; set; } = "[]";
    public int Questions { get; set; }
    public int? Score { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
}

public sealed class ItemSummary
{
    public Guid ItemId { get; set; }
    public Guid CourseId { get; set; }
    public Guid TopicId { get; set; }
    public required string Type { get; set; }
    public required string Stem { get; set; }
}

public sealed class UserSettings
{
    public Guid UserId { get; set; }
    public double RequestedRetention { get; set; } = 0.9;
    public int DailyTargetMinutes { get; set; } = 30;
    public int NewPerDay { get; set; } = 25;
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class DayLedger
{
    public Guid UserId { get; set; }
    public DateOnly Day { get; set; }
    public int Reviews { get; set; }
    public int DueLeft { get; set; }
    public bool Kept { get; set; }
    public string Outcome { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class StreakState
{
    public Guid UserId { get; set; }
    public int Current { get; set; }
    public int Best { get; set; }
    public int Reserves { get; set; }
    public DateOnly ReserveRefillOn { get; set; }
    public DateOnly LastReconciled { get; set; }
    public DateOnly WeekStart { get; set; }
    public int RestUsed { get; set; }
    public int WeeklyTarget { get; set; }
    public DateOnly? PausedFrom { get; set; }
    public DateOnly? PausedUntil { get; set; }
    public DateOnly? LastCovered { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ProcessedEvent
{
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}
