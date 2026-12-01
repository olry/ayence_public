using Ayence.Library.Validation;

namespace Ayence.Tests;

public sealed class ItemValidatorTests
{
    private static readonly HashSet<string> Topics = ["abg", "copd"];

    private static ItemDraft Draft(string type, string topic = "abg", string? source = "Seed") => new(
        Key: "x1", Type: type, Topic: topic, Source: source, Verify: null, Tags: null,
        Front: null, Back: null, Extra: null, Text: null, Stem: null, SelectAll: null, Options: null, Teaching: null,
        Scenario: null, Vitals: null, Steps: null, Prompt: null, KeyPoints: null);

    [Fact]
    public void Valid_card_passes()
    {
        var d = Draft("card") with { Front = "Q?", Back = "A" };
        Assert.Empty(ItemValidator.Validate(d, Topics));
    }

    public static TheoryData<ItemDraft, string> Rejections() => new()
    {
        { Draft("card", source: null) with { Front = "Q?", Back = "A" }, "no source reference" },
        { Draft("mcq") with { Stem = "?", Options = [new OptionDraft("A", true, "because"), new OptionDraft("B", false, null)] }, "option 1 has no rationale" },
        { Draft("mcq") with { Stem = "?", Options = [new OptionDraft("A", false, "r"), new OptionDraft("B", false, "r")] }, "mcq has no correct option" },
        { Draft("case") with { Scenario = "72yo", Steps = [new StepDraft("What first?", null, null, null)] }, "step 0 has no answer" },
        { Draft("recall") with { Prompt = "Explain" }, "recall needs keyPoints" },
        { Draft("poem"), "bad type 'poem'" },
    };

    [Theory]
    [MemberData(nameof(Rejections))]
    public void Invalid_item_is_rejected_with_its_error(ItemDraft draft, string error) =>
        Assert.Contains(error, ItemValidator.Validate(draft, Topics));

    [Fact]
    public void Unknown_topic_is_rejected()
    {
        var d = Draft("card", topic: "nope") with { Front = "Q?", Back = "A" };
        Assert.Contains(ItemValidator.Validate(d, Topics), e => e.StartsWith("unknown topic"));
    }

    [Fact]
    public void Cloze_needs_at_least_one_blank()
    {
        Assert.Contains("cloze has no {{blanks}}", ItemValidator.Validate(Draft("cloze") with { Text = "no blanks here" }, Topics));
        Assert.Empty(ItemValidator.Validate(Draft("cloze") with { Text = "pH is {{7.35-7.45}}" }, Topics));
    }

    [Fact]
    public void Multiple_correct_answers_require_selectAll()
    {
        var d = Draft("mcq") with
        {
            Stem = "?", Options = [new OptionDraft("A", true, "r"), new OptionDraft("B", true, "r")],
        };
        Assert.Contains("multiple correct answers but selectAll is not set", ItemValidator.Validate(d, Topics));
        Assert.Empty(ItemValidator.Validate(d with { SelectAll = true }, Topics));
    }
}
