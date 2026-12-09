namespace RagAssistant.Web.Authentication;

/// <summary>
/// Validates the <c>returnUrl</c> supplied to the sign-in page.
/// </summary>
/// <remarks>
/// Only application-local paths are accepted. Absolute URLs, protocol-relative URLs and anything
/// containing a backslash are rejected so that the login page cannot be used as an open redirect.
/// </remarks>
public static class ReturnUrlValidator
{
    /// <summary>
    /// The authenticated home page. The public landing page owns "/", so a successful sign-in
    /// continues to the dashboard instead of returning to the marketing page.
    /// </summary>
    public const string DefaultReturnUrl = "/home";

    private const string LoginPath = "/login";

    private const string RegisterPath = "/register";

    /// <summary>
    /// Returns <paramref name="returnUrl"/> when it is a safe local path, otherwise
    /// <see cref="DefaultReturnUrl"/>.
    /// </summary>
    public static string Sanitize(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return DefaultReturnUrl;
        }

        var candidate = returnUrl.Trim();

        // A local path always starts with a single forward slash.
        if (candidate.Length < 2 || candidate[0] != '/')
        {
            return DefaultReturnUrl;
        }

        // "//host", "/\host" and "\\host" are treated as protocol-relative by browsers.
        if (candidate[1] is '/' or '\\')
        {
            return DefaultReturnUrl;
        }

        if (candidate.Contains('\\', StringComparison.Ordinal)
            || candidate.Contains("://", StringComparison.Ordinal))
        {
            return DefaultReturnUrl;
        }

        if (candidate.Any(char.IsControl))
        {
            return DefaultReturnUrl;
        }

        if (!Uri.TryCreate(candidate, UriKind.Relative, out _))
        {
            return DefaultReturnUrl;
        }

        // Never send an authenticated user back to an authentication page. Both auth pages redirect
        // authenticated users away, so returning to either one would create a redirect loop.
        var path = candidate.Split('?', '#')[0];

        if (IsPath(path, LoginPath) || IsPath(path, RegisterPath))
        {
            return DefaultReturnUrl;
        }

        return candidate;
    }

    private static bool IsPath(string path, string expected)
        => path.StartsWith(expected, StringComparison.OrdinalIgnoreCase)
            && (path.Length == expected.Length || path[expected.Length] is '/' or '?' or '#');
}
