using System.Xml.Linq;
using Microsoft.Extensions.Options;

namespace RagAssistant.Web.Seo;

/// <summary>
/// Resolves page metadata and builds absolute canonical URLs / sitemap entries from the configured
/// public base URL. When no valid base URL is configured, canonical URLs are omitted and no sitemap
/// is published, so no invented domain is ever emitted.
/// </summary>
public sealed class SeoService
{
    private readonly string? _publicBaseUrl;

    public SeoService(IOptions<SeoOptions> options, ILogger<SeoService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        var configured = options.Value.PublicBaseUrl;

        if (string.IsNullOrWhiteSpace(configured))
        {
            return;
        }

        if (Uri.TryCreate(configured.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            var absolute = uri.AbsoluteUri;
            _publicBaseUrl = absolute.EndsWith('/') ? absolute : absolute + "/";
        }
        else
        {
            logger.LogWarning(
                "Seo:PublicBaseUrl is not a valid absolute http(s) URL; canonical URLs and the sitemap are disabled.");
        }
    }

    public bool HasPublicBaseUrl => _publicBaseUrl is not null;

    public string? PublicBaseUrl => _publicBaseUrl;

    public SeoPageMetadata GetMetadataForPath(string? path) => SeoCatalog.Resolve(path);

    /// <summary>
    /// Returns the absolute canonical URL for an indexable page when a public base URL is
    /// configured; otherwise <c>null</c>.
    /// </summary>
    public string? GetCanonicalUrl(SeoPageMetadata page)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (!page.Indexable || _publicBaseUrl is null)
        {
            return null;
        }

        var relative = page.Path == "/" ? string.Empty : page.Path.TrimStart('/');

        return new Uri(new Uri(_publicBaseUrl), relative).AbsoluteUri;
    }

    /// <summary>
    /// Builds the sitemap XML for indexable pages, or returns <c>null</c> when no public base URL
    /// is configured.
    /// </summary>
    public string? BuildSitemapXml()
    {
        if (_publicBaseUrl is null)
        {
            return null;
        }

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        var urlEntries = SeoCatalog.Pages
            .Where(page => page.Indexable)
            .Select(page => GetCanonicalUrl(page))
            .Where(url => url is not null)
            .Select(url => new XElement(ns + "url", new XElement(ns + "loc", url)));

        var urlSet = new XElement(ns + "urlset", urlEntries);

        return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
            + urlSet.ToString(SaveOptions.DisableFormatting);
    }
}
