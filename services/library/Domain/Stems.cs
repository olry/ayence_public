using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ayence.Library.Domain;

public static partial class Stems
{
    [GeneratedRegex(@"\{\{([^}]+)\}\}")]
    internal static partial Regex Blank();

    public static string Of(ItemType type, string payloadJson)
    {
        using var doc = JsonDocument.Parse(payloadJson);
        var p = doc.RootElement;
        string? Str(string name) => p.ValueKind == JsonValueKind.Object && p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        var text = type switch
        {
            ItemType.Card => Str("front"),
            ItemType.Cloze => Blank().Replace(Str("text") ?? "", "____"),
            ItemType.Mcq => Str("stem"),
            ItemType.Case => Str("scenario"),
            ItemType.Recall => Str("prompt"),
            _ => null,
        } ?? "";
        return text.Length <= 300 ? text : text[..297] + "...";
    }
}
