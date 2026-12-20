namespace RagAssistant.Web.Tenancy;

public enum TenantRequestKind
{
    TenantIndependent,
    TenantRequired,
    Unclassified,
}

public static class TenantRequestClassifier
{
    public const string HeaderName = "X-Tenant-Id";

    public static TenantRequestKind Classify(HttpMethod method, Uri? requestUri)
    {
        var path = NormalizePath(requestUri);

        if (path.Length == 0)
        {
            return TenantRequestKind.Unclassified;
        }

        if (path.StartsWith("api/auth/", StringComparison.Ordinal))
        {
            return TenantRequestKind.TenantIndependent;
        }

        if (IsExactOrChild(path, "api/test")
            || IsExactOrChild(path, "api/platform")
            || IsExactOrChild(path, "api/roles")
            || IsExactOrChild(path, "api/permissions")
            || IsExactOrChild(path, "api/users")
            || IsExactOrChild(path, "api/demo"))
        {
            return TenantRequestKind.TenantIndependent;
        }

        if (method == HttpMethod.Get && path.Equals("api/account/workspaces", StringComparison.Ordinal))
        {
            return TenantRequestKind.TenantIndependent;
        }

        if (method == HttpMethod.Get && path.Equals("api/account/plans", StringComparison.Ordinal))
        {
            return TenantRequestKind.TenantIndependent;
        }

        if (method == HttpMethod.Post && path.Equals("api/tenants", StringComparison.Ordinal))
        {
            return TenantRequestKind.TenantIndependent;
        }

        if (IsExactOrChild(path, "api/documents")
            || IsExactOrChild(path, "api/chat")
            || IsExactOrChild(path, "api/account/workspaces/current")
            || IsExactOrChild(path, "api/account/purchases")
            || IsExactOrChild(path, "api/tenants/current/members"))
        {
            return TenantRequestKind.TenantRequired;
        }

        return TenantRequestKind.Unclassified;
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
