using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Attaches the bearer access token to outgoing RagAssistant API requests and recovers from a
/// single expired token by refreshing and replaying the request once.
/// </summary>
/// <remarks>
/// <para>
/// Registered on the generated typed <c>IClient</c> pipeline only. The refresh channel uses a
/// separate <see cref="HttpClient"/> without this handler, which keeps the dependency graph
/// acyclic (<c>IClient → handler → token store → refresh channel</c>).
/// </para>
/// <para>
/// Must be registered as <b>transient</b>: it depends on the scoped token store.
/// </para>
/// </remarks>
public sealed class AuthenticationHeaderHandler : DelegatingHandler
{
    private static readonly string[] AuthenticationPaths =
    [
        "api/auth/login",
        "api/auth/refresh",
        "api/auth/register",
        "api/auth/logout",
    ];

    private readonly ITokenStore _tokenStore;
    private readonly ILogger<AuthenticationHeaderHandler> _logger;

    public AuthenticationHeaderHandler(
        ITokenStore tokenStore,
        ILogger<AuthenticationHeaderHandler> logger)
    {
        _tokenStore = tokenStore;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var isAuthenticationRequest = IsAuthenticationEndpoint(request.RequestUri);

        string? accessToken = null;

        if (!isAuthenticationRequest)
        {
            accessToken = await _tokenStore.GetValidAccessTokenAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            }
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode != HttpStatusCode.Unauthorized
            || isAuthenticationRequest
            || string.IsNullOrWhiteSpace(accessToken))
        {
            return response;
        }

        // The token was accepted by us but rejected by the API (revoked, rotated elsewhere, ...).
        var refreshed = await _tokenStore.RefreshAsync(
            cancellationToken,
            force: true,
            rejectedAccessToken: accessToken);

        if (refreshed is null || string.IsNullOrWhiteSpace(refreshed.AccessToken))
        {
            return response;
        }

        var retryRequest = TryClone(request);

        if (retryRequest is null)
        {
            _logger.LogDebug(
                "The request body cannot be buffered; the 401 response is returned without a retry.");
            return response;
        }

        retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);

        response.Dispose();
        return await base.SendAsync(retryRequest, cancellationToken);
    }

    private static bool IsAuthenticationEndpoint(Uri? requestUri)
    {
        var path = requestUri?.OriginalString;

        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        foreach (var authenticationPath in AuthenticationPaths)
        {
            if (path.EndsWith(authenticationPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Clones the request so it can be sent a second time. Only buffered bodies can be replayed;
    /// streaming uploads (multipart/form-data) return <c>null</c> and are never retried.
    /// </summary>
    private static HttpRequestMessage? TryClone(HttpRequestMessage request)
    {
        try
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri)
            {
                Version = request.Version,
                VersionPolicy = request.VersionPolicy,
            };

            if (request.Content is not null)
            {
                switch (request.Content)
                {
                    case StringContent stringContent:
                        clone.Content = new StringContent(stringContent.ReadAsStringAsync().GetAwaiter().GetResult());
                        break;
                    case ByteArrayContent byteArrayContent:
                        clone.Content = new ByteArrayContent(byteArrayContent.ReadAsByteArrayAsync().GetAwaiter().GetResult());
                        break;
                    case JsonContent jsonContent:
                        // JsonContent has no public constructor; re-wrap the serialized payload.
                        clone.Content = new StringContent(
                            jsonContent.ReadAsStringAsync().GetAwaiter().GetResult(),
                            System.Text.Encoding.UTF8,
                            "application/json");
                        break;
                    case ReadOnlyMemoryContent readOnlyMemoryContent:
                        clone.Content = new ReadOnlyMemoryContent(readOnlyMemoryContent.ReadAsByteArrayAsync().GetAwaiter().GetResult());
                        break;
                    default:
                        return null;
                }

                clone.Content.Headers.Clear();

                foreach (var header in request.Content.Headers)
                {
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            foreach (var header in request.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            return clone;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
