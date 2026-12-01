using Ayence.Learning.Domain;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Learning.Persistence;

public sealed class LearningDbContext(DbContextOptions<LearningDbContext> options) : DbContext(options)
{
    public DbSet<ItemState> States => Set<ItemState>();
    public DbSet<ReviewLog> Reviews => Set<ReviewLog>();
    public DbSet<ExamAttempt> Exams => Set<ExamAttempt>();
    public DbSet<ItemSummary> Items => Set<ItemSummary>();
    public DbSet<ProcessedEvent> Processed => Set<ProcessedEvent>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<UserSettings> Settings => Set<UserSettings>();
    public DbSet<DayLedger> Days => Set<DayLedger>();
    public DbSet<StreakState> Streaks => Set<StreakState>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ItemState>(e =>
        {
            e.HasKey(x => new { x.UserId, x.ItemId });
            e.HasIndex(x => new { x.UserId, x.CourseId });
            e.HasIndex(x => new { x.UserId, x.Due });
        });
        b.Entity<ReviewLog>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.Day });
            e.HasIndex(x => new { x.UserId, x.CourseId });
        });
        b.Entity<ExamAttempt>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.CourseId });
        });
        b.Entity<ItemSummary>(e =>
        {
            e.HasKey(x => x.ItemId);
            e.HasIndex(x => x.CourseId);
            e.Property(x => x.Stem).HasMaxLength(300);
        });
        b.Entity<ProcessedEvent>(e => e.HasKey(x => x.EventId));
        b.Entity<UserSettings>(e => e.HasKey(x => x.UserId));
        b.Entity<DayLedger>(e =>
        {
            e.HasKey(x => new { x.UserId, x.Day });
            e.Property(x => x.Outcome).HasMaxLength(16);
        });
        b.Entity<StreakState>(e => e.HasKey(x => x.UserId));
        b.ConfigureOutbox();
    }
}
