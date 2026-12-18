using RagAssistant.Client.Configuration;
using RagAssistant.Client.Generated;
using GeneratedClient = RagAssistant.Client.Generated.Client;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Refresh-token channel built on the generated NSwag client, but over the dedicated
/// <see cref="ApiClientNames.Refresh"/> <see cref="HttpClient"/> (no bearer handler, no recursion).
/// </summary>
internal sealed class RefreshTokenApi : IRefreshTokenApi
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshTokenApi> _logger;

    public RefreshTokenApi(
        IHttpClientFactory httpClientFactory,
        TimeProvider timeProvider,
        ILogger<RefreshTokenApi> logger)
    {
        _httpClientFactory = httpClientFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TokenSet?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        // The HTTP client is created per call and disposed afterwards (the generated client does
        // not dispose it: disposeHttpClient = false).
        using var httpClient = _httpClientFactory.CreateClient(ApiClientNames.Refresh);

        // Reuse the generated client and DTOs instead of hand-rolling the contract.
        var client = new GeneratedClient(httpClient);

        try
        {
            var response = await client.RefreshAsync(
                new RefreshTokenRequest { RefreshToken = refreshToken },
                cancellationToken);

            if (response is null
                || !response.IsSuccess
                || response.Value is null
                || string.IsNullOrWhiteSpace(response.Value.AccessToken))
            {
                _logger.LogInformation(
                    "The refresh-token request was rejected by the API (application status {StatusCode}).",
                    response?.StatusCode);
                return null;
            }

            return TokenSet.FromResult(response.Value, _timeProvider.GetUtcNow());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("The refresh-token request timed out.");
            return null;
        }
        catch (ApiException ex)
        {
            // Never log the response body: it may echo request details.
            _logger.LogWarning("The refresh-token request failed with HTTP {StatusCode}.", ex.StatusCode);
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("The refresh-token request failed: the API could not be reached ({Error}).", ex.HttpRequestError);
            return null;
        }
    }
}
