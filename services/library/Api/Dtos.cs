using System.Text.Json;
using Ayence.Library.Domain;
using Ayence.Library.Validation;

namespace Ayence.Library.Api;

public sealed record CreateCourse(string Name, string? Subject, string? Curriculum, string? Units, string? ExamStyle, string? Language);

public sealed record UpdateCourse(string? Name, string? Code, string? ExamOn);

public sealed record CourseDto(Guid Id, string Name, string Subject, string Curriculum, string Units, string ExamStyle,
    string Language, Visibility Visibility, CourseRole Role, int TopicCount, int ItemCount, DateTimeOffset CreatedAt, string Code, DateOnly? ExamOn);

public sealed record CreateInvite(int? ExpiresInDays);
public sealed record InviteDto(string Code, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, int Uses);
public sealed record MemberDto(Guid UserId, string? Name, CourseRole Role, DateTimeOffset JoinedAt);

public sealed record TopicDto(Guid Id, Guid CourseId, string Slug, string Name, string Blurb, int Order, int ItemCount);

public sealed record NoteDto(Guid Id, Guid TopicId, string Title, string Html, string Source);

public sealed record ItemDto(Guid Id, Guid CourseId, Guid TopicId, string Topic, string Key, string Type, string[] Tags,
    string Source, bool Verify, Guid? OriginItemId, Guid? OriginCourseId, int Version, JsonElement Payload);

public sealed record ValidationFailure(int Index, string? Id, IReadOnlyList<string> Errors);

public sealed record ItemsCreated(int Created, Guid[] Ids);

public sealed record ItemBatch(TopicDraft[]? Topics, ItemDraft[] Items);

public sealed record ItemPatch(string? Topic, string? Source, string? Front, string? Back, string? Extra, string? Text);

public sealed record LegacyBundle(TopicDraft[] Topics, NoteDraft[]? Notes, ItemDraft[] Items);

public sealed record ImportResult(int Topics, int Notes, int Items, ValidationFailure[] Rejected);
