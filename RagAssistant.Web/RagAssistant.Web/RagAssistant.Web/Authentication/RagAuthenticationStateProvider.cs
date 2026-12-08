using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging.Abstractions;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Exposes the identity held by the current circuit's <see cref="ITokenStore"/> to the Blazor
/// authorization infrastructure.
/// </summary>
/// <remarks>
/// <para>
/// The state is derived from the server-side token store, so it survives re-renders without another
/// round-trip and disappears as soon as the tokens are cleared (logout, expired refresh token).
/// </para>
/// <para>
/// The token payload is not validated here; it is only mapped to claims for display and routing.
/// Authorization decisions are enforced by the API for every request.
/// </para>
/// </remarks>
public sealed class RagAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState AnonymousState =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private readonly ITokenStore _tokenStore;
    private readonly IAccessTokenReader _accessTokenReader;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RagAuthenticationStateProvider> _logger;

    private bool _disposed;

    public RagAuthenticationStateProvider(
        ITokenStore tokenStore,
        IAccessTokenReader accessTokenReader,
        TimeProvider timeProvider,
        ILogger<RagAuthenticationStateProvider>? logger = null)
    {
        _tokenStore = tokenStore;
        _accessTokenReader = accessTokenReader;
        _timeProvider = timeProvider;
        _logger = logger ?? NullLogger<RagAuthenticationStateProvider>.Instance;

        _tokenStore.TokensChanged += OnTokensChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            return await BuildAuthenticationStateAsync();
        }
        catch (Exception ex)
        {
            // The authentication state must never break rendering: fall back to anonymous and let
            // the redirect-to-login path take over.
            _logger.LogError(ex, "The authentication state could not be resolved.");
            return AnonymousState;
        }
    }

    private async Task<AuthenticationState> BuildAuthenticationStateAsync()
    {
        var tokens = await _tokenStore.GetAsync();

        if (tokens is null
            || string.IsNullOrWhiteSpace(tokens.AccessToken)
            || tokens.IsRefreshTokenExpired(_timeProvider.GetUtcNow()))
        {
            return AnonymousState;
        }

        var principal = _accessTokenReader.CreatePrincipal(tokens);

        return principal.Identity?.IsAuthenticated == true
            ? new AuthenticationState(principal)
            : AnonymousState;
    }

    private void OnTokensChanged()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
        catch (Exception ex)
        {
            // Raised when the circuit has already been torn down.
            _logger.LogDebug(ex, "The authentication state change could not be published.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tokenStore.TokensChanged -= OnTokensChanged;
    }
}
