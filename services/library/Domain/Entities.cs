namespace Ayence.Library.Domain;

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum Visibility { Private, Link, Public }
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
public enum CourseRole { Owner, Member }
public enum ItemType { Card, Cloze, Mcq, Case, Recall }

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public required string Name { get; set; }
    public string Code { get; set; } = "";
    public DateOnly? ExamOn { get; set; }
    public string Subject { get; set; } = "";
    public string Curriculum { get; set; } = "";
    public string Units { get; set; } = "";
    public string ExamStyle { get; set; } = "";
    public string Language { get; set; } = "en";
    public Visibility Visibility { get; set; } = Visibility.Private;
    public string? License { get; set; }
    public string? Profession { get; set; }
    public string? Programme { get; set; }
    public string? Module { get; set; }
    public string? Level { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public List<CourseMember> Members { get; set; } = [];
}

public sealed class CourseMember
{
    public Guid CourseId { get; set; }
    public Guid UserId { get; set; }
    public CourseRole Role { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
}

public sealed class Person
{
    public Guid UserId { get; set; }
    public required string DisplayName { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
}

public sealed class CourseInvite
{
    public required string Code { get; set; }
    public Guid CourseId { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public int Uses { get; set; }
    public bool IsActive(DateTimeOffset now) => RevokedAt is null && (ExpiresAt is null || ExpiresAt > now);
}

public sealed class Topic
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public string Blurb { get; set; } = "";
    public int Order { get; set; }
}

public sealed class Note
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid TopicId { get; set; }
    public required string Title { get; set; }
    public string Html { get; set; } = "";
    public string Source { get; set; } = "";
}

public sealed class Item
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid TopicId { get; set; }
    public required string Key { get; set; }
    public ItemType Type { get; set; }
    public string TagsJson { get; set; } = "[]";
    public required string Source { get; set; }
    public bool Verify { get; set; }
    public required string Payload { get; set; }
    public Guid? OriginItemId { get; set; }
    public Guid? OriginCourseId { get; set; }
    public int Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
}
