using Ayence.Library.Domain;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Library.Persistence;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseMember> Members => Set<CourseMember>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<CourseInvite> Invites => Set<CourseInvite>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<Source> Sources => Set<Source>();
    public DbSet<SourcePage> SourcePages => Set<SourcePage>();
    public DbSet<ProcessedEvent> Processed => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ConfigureOutbox();
        b.Entity<ProcessedEvent>(e => e.HasKey(x => x.EventId));
        b.Entity<Source>(e =>
        {
            e.HasKey(x => x.MaterialId);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.HasIndex(x => x.CourseId);
        });
        b.Entity<SourcePage>(e =>
        {
            e.HasKey(x => new { x.MaterialId, x.Number });
            e.HasIndex(x => x.CourseId);
            e.HasOne<Source>().WithMany().HasForeignKey(x => x.MaterialId).OnDelete(DeleteBehavior.Cascade);
            e.HasGeneratedTsVectorColumn(x => x.SearchVector, "english", x => new { x.Text });
            e.HasIndex(x => x.SearchVector).HasMethod("GIN");
        });
        b.Entity<Course>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Code).HasMaxLength(40);
            e.Property(x => x.Visibility).HasConversion<string>();
            e.HasMany(x => x.Members).WithOne().HasForeignKey(m => m.CourseId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.OwnerId);
        });
        b.Entity<CourseInvite>(e =>
        {
            e.HasKey(x => x.Code);
            e.Property(x => x.Code).HasMaxLength(32);
            e.HasIndex(x => x.CourseId);
            e.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<CourseMember>(e =>
        {
            e.HasKey(x => new { x.CourseId, x.UserId });
            e.Property(x => x.Role).HasConversion<string>();
            e.HasIndex(x => x.UserId);
        });
        b.Entity<Person>(e =>
        {
            e.HasKey(x => x.UserId);
            e.Property(x => x.DisplayName).HasMaxLength(80);
        });
        b.Entity<Topic>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CourseId, x.Slug }).IsUnique();
            e.HasOne<Course>().WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Note>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CourseId, x.TopicId });
            e.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Item>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasConversion<string>();
            e.HasIndex(x => new { x.CourseId, x.Key }).IsUnique();
            e.HasIndex(x => new { x.CourseId, x.TopicId });
            e.HasIndex(x => x.OriginItemId);
            e.HasOne<Topic>().WithMany().HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
