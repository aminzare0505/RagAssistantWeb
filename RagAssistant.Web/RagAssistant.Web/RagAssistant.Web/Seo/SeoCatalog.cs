namespace RagAssistant.Web.Seo;

/// <summary>
/// Single source of truth for route metadata. The same definitions feed the static document head
/// (initial HTML), the client-side head updater and the sitemap.
/// </summary>
public static class SeoCatalog
{
    public const string SiteName = "RagAssistant";
    public const string OpenGraphLocale = "fa_IR";

    private const string LandingDescription =
        "RagAssistant یک دستیار هوشمند مبتنی بر تولید افزوده بازیابی (RAG) است که اسناد سازمانی را جست‌وجو می‌کند و پاسخ‌های مستند ارائه می‌دهد.";

    private const string LoginDescription =
        "ورود به حساب کاربری RagAssistant برای دسترسی به اسناد سازمانی و گفتگوی هوشمند.";

    private const string RegisterDescription =
        "ساخت حساب کاربری جدید در RagAssistant برای جست‌وجوی اسناد سازمانی و دریافت پاسخ‌های مستند.";

    public static SeoPageMetadata Landing { get; } = new(
        Path: "/",
        Title: "RagAssistant | دستیار هوشمند اسناد",
        Description: LandingDescription,
        Robots: null,
        Indexable: true,
        IncludeOpenGraph: true);

    public static SeoPageMetadata Login { get; } = new(
        Path: "/login",
        Title: "ورود | RagAssistant",
        Description: LoginDescription,
        Robots: "noindex, follow",
        Indexable: false);

    public static SeoPageMetadata Register { get; } = new(
        Path: "/register",
        Title: "ثبت‌نام | RagAssistant",
        Description: RegisterDescription,
        Robots: "noindex, follow",
        Indexable: false);

    public static SeoPageMetadata Home { get; } = new(
        Path: "/home",
        Title: "خانه | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Documents { get; } = new(
        Path: "/documents",
        Title: "اسناد | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Chat { get; } = new(
        Path: "/chat",
        Title: "گفتگو با اسناد | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Account { get; } = new(
        Path: "/account",
        Title: "حساب کاربری | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Organization { get; } = new(
        Path: "/organization",
        Title: "سازمان و اعضا | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Usage { get; } = new(
        Path: "/usage",
        Title: "طرح و مصرف | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Plans { get; } = new(
        Path: "/plans",
        Title: "طرح‌ها و خرید | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Counter { get; } = new(
        Path: "/counter",
        Title: "Counter",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Weather { get; } = new(
        Path: "/weather",
        Title: "Weather",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata Error { get; } = new(
        Path: "/Error",
        Title: "Error",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static SeoPageMetadata NotFound { get; } = new(
        Path: "/not-found",
        Title: "Not Found | RagAssistant",
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    /// <summary>Fallback metadata for unknown routes.</summary>
    public static SeoPageMetadata Unknown { get; } = new(
        Path: "/",
        Title: SiteName,
        Description: null,
        Robots: "noindex, nofollow",
        Indexable: false);

    public static IReadOnlyList<SeoPageMetadata> Pages { get; } =
    [
        Landing,
        Login,
        Register,
        Home,
        Documents,
        Chat,
        Account,
        Organization,
        Usage,
        Plans,
        Counter,
        Weather,
        Error,
        NotFound,
    ];

    public static SeoPageMetadata Resolve(string? path)
    {
        var normalized = NormalizePath(path);

        foreach (var page in Pages)
        {
            if (string.Equals(page.Path, normalized, StringComparison.OrdinalIgnoreCase))
            {
                return page;
            }
        }

        return Unknown;
    }

    private static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var value = path.Trim();
        var cut = value.IndexOfAny(['?', '#']);

        if (cut >= 0)
        {
            value = value[..cut];
        }

        if (!value.StartsWith('/'))
        {
            value = "/" + value;
        }

        if (value.Length > 1)
        {
            value = value.TrimEnd('/');

            if (value.Length == 0)
            {
                value = "/";
            }
        }

        return value;
    }
}
