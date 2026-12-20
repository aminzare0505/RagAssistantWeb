namespace RagAssistant.Web.Demo;

public static class DemoRequestClassifier
{
    public const string HeaderName = "X-Demo-Token";

    public static bool AllowsDemoToken(HttpMethod method, Uri? requestUri)
    {
        var path = NormalizePath(requestUri);

        if (path.Length == 0)
        {
            return false;
        }

        if (method == HttpMethod.Post && path.Equals("api/demo/sessions", StringComparison.Ordinal))
        {
            return true;
        }

        if (method == HttpMethod.Get && path.Equals("api/demo/sessions/current", StringComparison.Ordinal))
        {
            return true;
        }

        if (IsExactOrChild(path, "api/documents") || IsExactOrChild(path, "api/chat"))
        {
            return true;
        }

        if (method == HttpMethod.Get
            && (path.Equals("api/account/workspaces/current/limits", StringComparison.Ordinal)
                || path.Equals("api/account/workspaces/current/usage", StringComparison.Ordinal)
                || path.Equals("api/account/workspaces/current/subscription", StringComparison.Ordinal)))
        {
            return true;
        }

        return false;
    }

    private static string NormalizePath(Uri? requestUri)
    {
        if (requestUri is null)
        {
            return string.Empty;
        }

        var raw = requestUri.IsAbsoluteUri ? requestUri.AbsolutePath : requestUri.OriginalString;
        var end = raw.IndexOfAny(['?', '#']);

        if (end >= 0)
        {
            raw = raw[..end];
        }

        raw = raw.Trim('/');

        if (raw.Length == 0)
        {
            return string.Empty;
        }

        var marker = raw.IndexOf("api/", StringComparison.OrdinalIgnoreCase);

        if (marker >= 0 && (marker == 0 || raw[marker - 1] == '/'))
        {
            raw = raw[marker..];
        }

        return raw.Trim('/').ToLowerInvariant();
    }

    private static bool IsExactOrChild(string path, string prefix)
        => path.Equals(prefix, StringComparison.Ordinal)
           || (path.Length > prefix.Length
               && path.StartsWith(prefix, StringComparison.Ordinal)
               && path[prefix.Length] == '/');
}
