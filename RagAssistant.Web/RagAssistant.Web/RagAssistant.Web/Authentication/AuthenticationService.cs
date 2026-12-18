using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Implementation of the authentication use cases on top of the generated API client.
/// </summary>
/// <remarks>
/// <para>
/// Responsibilities are limited to orchestrating: the HTTP contract is owned by
/// <see cref="IClient"/>, the token custody by <see cref="ITokenStore"/> and the identity
/// projection by <see cref="IAccessTokenReader"/>.
/// </para>
/// <para>
/// Tokens and passwords are never logged. Failures are translated into
/// <see cref="AuthenticationMessages"/> so that no exception detail reaches the UI.
/// </para>
/// </remarks>
public sealed class AuthenticationService : IAuthenticationService
{
    private readonly IClient _client;
    private readonly ITokenStore _tokenStore;
    private readonly IAccessTokenReader _accessTokenReader;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AuthenticationService> _logger;
    private readonly LocalizationService _loc;

    public AuthenticationService(
        IClient client,
        ITokenStore tokenStore,
        IAccessTokenReader accessTokenReader,
        TimeProvider timeProvider,
        LocalizationService loc,
        ILogger<AuthenticationService>? logger = null)
    {
        _client = client;
        _tokenStore = tokenStore;
        _accessTokenReader = accessTokenReader;
        _timeProvider = timeProvider;
        _loc = loc;
        _logger = logger ?? NullLogger<AuthenticationService>.Instance;
    }

    public bool IsAuthenticated => _tokenStore.CurrentTokens is not null;

    public async Task<LoginResult> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return LoginResult.Failure(_loc["Validation.UsernameRequired"]);
        }

        if (string.IsNullOrEmpty(password))
        {
            return LoginResult.Failure(_loc["Validation.PasswordRequired"]);
        }

        try
        {
            // The DTO is the generated one; nothing is duplicated on the web side.
            var response = await _client.LoginAsync(
                new LoginRequest { Username = username.Trim(), Password = password },
                cancellationToken);

            if (response is null)
            {
                _logger.LogWarning("The sign-in endpoint returned an empty response.");
                return LoginResult.Failure(_loc["Auth.Msg.Unexpected"]);
            }

            if (!response.IsSuccess)
            {
                _logger.LogInformation(
                    "The sign-in endpoint rejected the request with status code {StatusCode}.",
                    response.StatusCode);

                return LoginResult.Failure(MapStatusCode(response.StatusCode));
            }

            var result = response.Value;

            if (result is null || string.IsNullOrWhiteSpace(result.AccessToken))
            {
                _logger.LogWarning("The sign-in endpoint reported success without an access token.");
                return LoginResult.Failure(_loc["Auth.Msg.Unexpected"]);
            }

            var tokens = TokenSet.FromResult(result, _timeProvider.GetUtcNow());
            await _tokenStore.SetAsync(tokens, cancellationToken);

            var user = await GetCurrentUserAsync(cancellationToken)
                ?? throw new InvalidOperationException("The token set could not be projected onto a user.");

            return LoginResult.Success(user);
        }
        catch (ApiException ex)
        {
            // The generated client only accepts HTTP 200; everything else (including the 204 the
            // API returns for invalid credentials) surfaces here. The response body is never
            // surfaced, only the status code is mapped.
            _logger.LogInformation("The sign-in request failed with HTTP {StatusCode}.", ex.StatusCode);
            return LoginResult.Failure(MapStatusCode(ex.StatusCode));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return LoginResult.Failure(_loc["Auth.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            // HttpClient timeout (the caller did not cancel).
            _logger.LogWarning("The sign-in request timed out.");
            return LoginResult.Failure(_loc["Auth.Msg.Timeout"]);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("The sign-in request failed at the transport level: {Error}.", ex.HttpRequestError);
            return LoginResult.Failure(_loc["Auth.Msg.NetworkError"]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The sign-in request failed unexpectedly.");
            return LoginResult.Failure(_loc["Auth.Msg.Unexpected"]);
        }
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        var tokens = await _tokenStore.GetAsync(cancellationToken);

        if (tokens is not null && !string.IsNullOrWhiteSpace(tokens.RefreshToken))
        {
            try
            {
                var response = await _client.LogoutAsync(
                    new RefreshTokenRequest { RefreshToken = tokens.RefreshToken },
                    cancellationToken);

                if (response is { IsSuccess: false })
                {
                    _logger.LogInformation(
                        "The sign-out endpoint rejected the request with status code {StatusCode}; the local session is cleared anyway.",
                        response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                // A server-side failure must never keep the user signed in on this circuit.
                _logger.LogWarning(ex, "The sign-out request failed; the local session is cleared anyway.");
            }
        }

        await _tokenStore.ClearAsync(cancellationToken);
    }

    public async Task<AuthenticationUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var tokens = await _tokenStore.GetAsync(cancellationToken);

        if (tokens is null || string.IsNullOrWhiteSpace(tokens.AccessToken))
        {
            return null;
        }

        var principal = _accessTokenReader.CreatePrincipal(tokens);
        return AuthenticationUser.FromPrincipal(principal);
    }

    public async Task<bool> RefreshTokenAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var refreshed = await _tokenStore.RefreshAsync(cancellationToken);
            return refreshed is not null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "The token refresh failed.");
            return false;
        }
    }

    /// <summary>
    /// Maps an HTTP status code returned by the API onto a user-facing message.
    /// </summary>
    private string MapStatusCode(int statusCode) => statusCode switch
    {
        // The API returns 204 No Content when the credentials are rejected.
        204 => _loc["Auth.Msg.InvalidCredentials"],
        (int)HttpStatusCode.BadRequest => _loc["Auth.Msg.BadRequest"],
        (int)HttpStatusCode.Unauthorized => _loc["Auth.Msg.InvalidCredentials"],
        (int)HttpStatusCode.Forbidden => _loc["Auth.Msg.Forbidden"],
        (int)HttpStatusCode.TooManyRequests => _loc["Auth.Msg.TooManyRequests"],
        >= 500 => _loc["Auth.Msg.ServerError"],
        _ => _loc["Auth.Msg.Unexpected"],
    };
}
