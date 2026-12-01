using Ayence.Material.Domain;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Material.Persistence;

public sealed class MaterialDbContext(DbContextOptions<MaterialDbContext> options) : DbContext(options)
{
    public DbSet<MaterialFile> Files => Set<MaterialFile>();
    public DbSet<MaterialPage> Pages => Set<MaterialPage>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<ProcessedEvent> Processed => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ConfigureOutbox();
        b.Entity<ProcessedEvent>(e => e.HasKey(x => x.EventId));
        b.Entity<MaterialFile>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.ContentType).HasMaxLength(120);
            e.Property(x => x.Sha256).HasMaxLength(64);
            e.Property(x => x.BlobKey).HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>();
            e.HasIndex(x => new { x.CourseId, x.Sha256 }).IsUnique();
            e.HasIndex(x => x.Status);
        });
        b.Entity<MaterialPage>(e =>
        {
            e.HasKey(x => new { x.FileId, x.Number });
            e.HasOne<MaterialFile>().WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
