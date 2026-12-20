namespace RagAssistant.Web.Seo;

/// <summary>
/// Metadata for a single route. <see cref="Indexable"/> is true only for public pages that may be
/// indexed; it also controls whether canonical/sitemap entries are emitted.
/// </summary>
public sealed record SeoPageMetadata(
    string Path,
    string Title,
    string? Description,
    string? Robots,
    bool Indexable,
    bool IncludeOpenGraph = false,
    string? EnglishTitle = null,
    string? EnglishDescription = null)
{
    public string GetTitle(string? language)
        => IsEnglish(language) && !string.IsNullOrWhiteSpace(EnglishTitle) ? EnglishTitle : Title;

    public string? GetDescription(string? language)
        => IsEnglish(language) ? (EnglishDescription ?? Description) : Description;

    private static bool IsEnglish(string? language)
        => string.Equals(language, "en", StringComparison.OrdinalIgnoreCase)
           || string.Equals(language, "en-us", StringComparison.OrdinalIgnoreCase)
           || string.Equals(language, "en-gb", StringComparison.OrdinalIgnoreCase);
}
