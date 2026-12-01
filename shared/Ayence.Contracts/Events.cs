namespace Ayence.Contracts.Events;

public abstract record IntegrationEvent(Guid EventId, DateTimeOffset OccurredAt);

public sealed record ItemsPublished(
    Guid EventId, DateTimeOffset OccurredAt,
    CourseId CourseId,
    IReadOnlyList<ItemSummary> Items) : IntegrationEvent(EventId, OccurredAt);

public sealed record ItemSummary(ItemId ItemId, TopicId TopicId, string Type, string Stem);

public sealed record ItemsRemoved(Guid EventId, DateTimeOffset OccurredAt, CourseId CourseId, IReadOnlyList<ItemId> Items) : IntegrationEvent(EventId, OccurredAt);

public sealed record ReviewRecorded(
    Guid EventId, DateTimeOffset OccurredAt,
    UserId UserId, ItemId ItemId, int Grade, bool? Correct) : IntegrationEvent(EventId, OccurredAt);

public sealed record MaterialExtracted(
    Guid EventId, DateTimeOffset OccurredAt,
    CourseId CourseId, MaterialId MaterialId, UserId UploadedBy, string FileName, int PageCount) : IntegrationEvent(EventId, OccurredAt);

public sealed record MaterialRemoved(
    Guid EventId, DateTimeOffset OccurredAt,
    CourseId CourseId, MaterialId MaterialId) : IntegrationEvent(EventId, OccurredAt);

public sealed record UserDeleted(Guid EventId, DateTimeOffset OccurredAt, UserId UserId) : IntegrationEvent(EventId, OccurredAt);

public sealed record UserProfileChanged(Guid EventId, DateTimeOffset OccurredAt, UserId UserId, string DisplayName) : IntegrationEvent(EventId, OccurredAt);

public sealed record CourseDeleted(Guid EventId, DateTimeOffset OccurredAt, CourseId CourseId) : IntegrationEvent(EventId, OccurredAt);

public sealed record CoursePublished(Guid EventId, DateTimeOffset OccurredAt, CourseId CourseId, UserId OwnerId) : IntegrationEvent(EventId, OccurredAt);
public sealed record ItemForked(Guid EventId, DateTimeOffset OccurredAt, ItemId OriginItemId, ItemId NewItemId, CourseId IntoCourseId) : IntegrationEvent(EventId, OccurredAt);
public sealed record ItemReported(Guid EventId, DateTimeOffset OccurredAt, ItemId ItemId, UserId ReporterId, string Reason) : IntegrationEvent(EventId, OccurredAt);
