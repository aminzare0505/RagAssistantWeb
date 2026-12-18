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
    bool IncludeOpenGraph = false);
