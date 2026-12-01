using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ayence.Library.Validation;

public sealed record ItemDraft(
    [property: JsonPropertyName("id")] string Key,
    string Type,
    string Topic,
    string? Source,
    bool? Verify,
    string[]? Tags,
    string? Front, string? Back, string? Extra,
    string? Text,
    string? Stem, bool? SelectAll, OptionDraft[]? Options, string? Teaching,
    string? Scenario, Dictionary<string, JsonElement>? Vitals, StepDraft[]? Steps,
    string? Prompt, string[]? KeyPoints);

public sealed record OptionDraft(string? Text, bool Correct, string? Rationale);
public sealed record StepDraft(string? Prompt, string[]? Options, string? Answer, string? Rationale);

public sealed record TopicDraft([property: JsonPropertyName("id")] string Slug, string Name, string? Blurb, int? Order);
public sealed record NoteDraft([property: JsonPropertyName("id")] string Key, string Topic, string Title, string? Html, string? Source);
