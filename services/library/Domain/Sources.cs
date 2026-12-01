using NpgsqlTypes;

namespace Ayence.Library.Domain;

public sealed class Source
{
    public Guid MaterialId { get; set; }
    public Guid CourseId { get; set; }
    public required string FileName { get; set; }
    public int PageCount { get; set; }
    public DateTimeOffset IndexedAt { get; set; }
}

public sealed class SourcePage
{
    public Guid MaterialId { get; set; }
    public Guid CourseId { get; set; }
    public int Number { get; set; }
    public required string Text { get; set; }
    public NpgsqlTsVector SearchVector { get; set; } = null!;
}

public sealed class ProcessedEvent
{
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}
