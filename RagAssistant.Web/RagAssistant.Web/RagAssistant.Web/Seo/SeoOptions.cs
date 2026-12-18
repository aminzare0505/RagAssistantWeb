namespace RagAssistant.Web.Seo;

/// <summary>
/// SEO configuration bound from the <c>Seo</c> section of configuration.
/// </summary>
public sealed class SeoOptions
{
    public const string SectionName = "Seo";

    /// <summary>
    /// Absolute public base URL used for canonical URLs, Open Graph URLs and the sitemap,
    /// for example <c>https://example.com/</c>. Leave empty when no verified public domain exists:
    /// canonical/OG URLs are then omitted and the sitemap is not published.
    /// </summary>
    public string? PublicBaseUrl { get; set; }
}
