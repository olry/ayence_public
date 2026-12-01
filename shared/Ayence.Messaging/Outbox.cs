using System.Text.Json;
using Ayence.Contracts.Events;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Messaging;

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public required string Type { get; set; }
    public required string Payload { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int Attempts { get; set; }
}

public static class OutboxExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void ConfigureOutbox(this ModelBuilder b) => b.Entity<OutboxMessage>(e =>
    {
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.PublishedAt, x.OccurredAt });
        e.Property(x => x.Type).HasMaxLength(120);
    });

    public static void Enqueue<TEvent>(this DbContext db, TEvent evt) where TEvent : IntegrationEvent =>
        db.Set<OutboxMessage>().Add(new OutboxMessage
        {
            Id = evt.EventId,
            Type = typeof(TEvent).Name,
            Payload = JsonSerializer.Serialize(evt, Json),
            OccurredAt = evt.OccurredAt,
        });
}
