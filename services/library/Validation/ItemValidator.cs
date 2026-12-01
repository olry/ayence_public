using Ayence.Library.Domain;

namespace Ayence.Library.Validation;

public static class ItemValidator
{
    public static IReadOnlyList<string> Validate(ItemDraft d, ISet<string> knownTopicSlugs)
    {
        var errors = new List<string>();
        void E(string m) => errors.Add(m);

        if (string.IsNullOrWhiteSpace(d.Key)) E("missing id");
        if (!TryParseType(d.Type, out var type)) E($"bad type '{d.Type}'");
        if (string.IsNullOrWhiteSpace(d.Topic) || !knownTopicSlugs.Contains(d.Topic)) E($"unknown topic '{d.Topic}'");
        if (string.IsNullOrWhiteSpace(d.Source)) E("no source reference");

        switch (type)
        {
            case ItemType.Card:
                if (string.IsNullOrWhiteSpace(d.Front) || string.IsNullOrWhiteSpace(d.Back)) E("card needs front and back");
                break;

            case ItemType.Cloze:
                if (string.IsNullOrWhiteSpace(d.Text)) E("cloze needs text");
                else if (!Stems.Blank().IsMatch(d.Text)) E("cloze has no {{blanks}}");
                break;

            case ItemType.Mcq:
                if (string.IsNullOrWhiteSpace(d.Stem)) E("mcq needs a stem");
                var opts = d.Options ?? [];
                if (opts.Length < 2) E("mcq needs >=2 options");
                var correct = opts.Count(o => o.Correct);
                if (correct == 0) E("mcq has no correct option");
                if (correct > 1 && d.SelectAll != true) E("multiple correct answers but selectAll is not set");
                for (var i = 0; i < opts.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(opts[i].Text)) E($"option {i} has no text");
                    if (string.IsNullOrWhiteSpace(opts[i].Rationale)) E($"option {i} has no rationale");
                }
                break;

            case ItemType.Case:
                if (string.IsNullOrWhiteSpace(d.Scenario)) E("case needs a scenario");
                var steps = d.Steps ?? [];
                if (steps.Length == 0) E("case needs steps");
                for (var i = 0; i < steps.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(steps[i].Prompt)) E($"step {i} has no prompt");
                    if (string.IsNullOrWhiteSpace(steps[i].Answer)) E($"step {i} has no answer");
                }
                break;

            case ItemType.Recall:
                if (string.IsNullOrWhiteSpace(d.Prompt)) E("recall needs a prompt");
                if (d.KeyPoints is null || d.KeyPoints.Length == 0) E("recall needs keyPoints");
                break;
        }

        return errors;
    }

    public static bool TryParseType(string? raw, out ItemType type)
    {
        type = default;
        return raw is not null && Enum.TryParse(raw, ignoreCase: true, out type);
    }
}
