namespace Ayence.Identity.Domain;

public static class Domains
{
    public static readonly IReadOnlySet<string> Codes = new HashSet<string>(StringComparer.Ordinal)
    {
        "nursing", "medicine", "pharmacy", "dentistry", "allied-health", "veterinary",
        "biology", "chemistry", "physics", "mathematics", "earth-environment",
        "engineering", "computer-science", "architecture",
        "business", "economics", "law", "accounting",
        "psychology", "education", "languages", "history-philosophy", "social-work", "arts-design",
        "other",
    };
}
