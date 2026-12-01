namespace Ayence.Material.Domain;

public enum MaterialStatus { Uploaded, Extracting, Extracted, Failed }

public sealed class MaterialFile
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid UploadedBy { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long Bytes { get; set; }
    public required string Sha256 { get; set; }
    public required string BlobKey { get; set; }
    public MaterialStatus Status { get; set; } = MaterialStatus.Uploaded;
    public int PageCount { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
    public DateTimeOffset? ExtractionStartedAt { get; set; }
    public DateTimeOffset? ExtractedAt { get; set; }
}

public sealed class ProcessedEvent
{
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}

public sealed class MaterialPage
{
    public Guid FileId { get; set; }
    public int Number { get; set; }
    public required string Text { get; set; }
}
