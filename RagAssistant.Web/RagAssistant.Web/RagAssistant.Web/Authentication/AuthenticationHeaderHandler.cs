using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RagAssistant.Web.Demo;
using RagAssistant.Web.Tenancy;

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
    private readonly ITenantSelection _tenantSelection;
    private readonly IDemoSessionState _demoSession;
    private readonly ILogger<AuthenticationHeaderHandler> _logger;

    public AuthenticationHeaderHandler(
        ITokenStore tokenStore,
        ITenantSelection tenantSelection,
        IDemoSessionState demoSession,
        ILogger<AuthenticationHeaderHandler> logger)
    {
        _tokenStore = tokenStore;
        _tenantSelection = tenantSelection;
        _demoSession = demoSession;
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
        }

        var demoToken = await ResolveDemoTokenAsync(
            request,
            accessToken,
            isAuthenticationRequest,
            cancellationToken);
        var isDemoRequest = !string.IsNullOrWhiteSpace(demoToken);

        ApplyRequestHeaders(request, accessToken, demoToken, isDemoRequest);

        var response = await base.SendAsync(request, cancellationToken);

        if (isDemoRequest && response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // A demo token has no refresh channel: 401 means the guest session is invalid,
            // expired or revoked, so the local guest state is ended immediately.
            var reason = _demoSession.IsClockExpired ? DemoEndReason.Expired : DemoEndReason.Invalid;

            try
            {
                await _demoSession.MarkEndedAsync(reason, CancellationToken.None);
            }
            catch (Exception exception)
            {
                _logger.LogDebug(exception, "The demo session state could not be cleared after a 401 response.");
            }

            return response;
        }

        if (response.StatusCode != HttpStatusCode.Unauthorized
            || isAuthenticationRequest
            || isDemoRequest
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

    private async Task<string?> ResolveDemoTokenAsync(
        HttpRequestMessage request,
        string? accessToken,
        bool isAuthenticationRequest,
        CancellationToken cancellationToken)
    {
        if (isAuthenticationRequest
            || !string.IsNullOrWhiteSpace(accessToken)
            || !DemoRequestClassifier.AllowsDemoToken(request.Method, request.RequestUri))
        {
            return null;
        }

        try
        {
            var token = await _demoSession.GetTokenAsync(cancellationToken);
            return string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogDebug(exception, "The demo session token could not be resolved for the request.");
            return null;
        }
    }

    private void ApplyRequestHeaders(
        HttpRequestMessage request,
        string? accessToken,
        string? demoToken,
        bool isDemoRequest)
    {
        var kind = TenantRequestClassifier.Classify(request.Method, request.RequestUri);

        if (isDemoRequest)
        {
            // Demo requests carry only the guest credential. The backend resolves the demo
            // workspace from the token, so no Authorization or tenant header is sent.
            request.Headers.Remove("Authorization");
            request.Headers.Remove(TenantRequestClassifier.HeaderName);
            request.Headers.Remove(DemoRequestClassifier.HeaderName);
            request.Headers.TryAddWithoutValidation(DemoRequestClassifier.HeaderName, demoToken);
            return;
        }

        request.Headers.Remove(DemoRequestClassifier.HeaderName);

        if (!string.IsNullOrWhiteSpace(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        switch (kind)
        {
            case TenantRequestKind.TenantIndependent:
                request.Headers.Remove(TenantRequestClassifier.HeaderName);
                return;

            case TenantRequestKind.TenantRequired:
                var tenantId = _tenantSelection.ActiveTenantPublicId;

                if (tenantId is null || tenantId == Guid.Empty)
                {
                    throw new TenantContextRequiredException();
                }

                request.Headers.Remove(TenantRequestClassifier.HeaderName);
                request.Headers.TryAddWithoutValidation(
                    TenantRequestClassifier.HeaderName,
                    tenantId.Value.ToString("D"));
                return;

            default:
                throw new InvalidOperationException(
                    $"The API request '{request.Method} {request.RequestUri}' is not classified for tenant context.");
        }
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
