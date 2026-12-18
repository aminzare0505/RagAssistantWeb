namespace RagAssistant.Web.Authentication;

/// <summary>
/// Server-side custody of the tokens issued by the RagAssistant API for the current circuit.
/// </summary>
/// <remarks>
/// Implementations must be registered as <b>scoped</b> services: one instance per Blazor circuit.
/// Tokens stay in server memory; the browser never receives them.
/// </remarks>
public interface ITokenStore
{
    /// <summary>Raised whenever the stored tokens change (login, refresh, logout, expiry).</summary>
    event Action? TokensChanged;

    /// <summary>Current snapshot; <c>null</c> when the user is anonymous.</summary>
    TokenSet? CurrentTokens { get; }

    /// <summary>Restores the token set from the persistence adapter. Safe to call multiple times.</summary>
    Task RestoreAsync(CancellationToken cancellationToken = default);

    Task<TokenSet?> GetAsync(CancellationToken cancellationToken = default);

    Task SetAsync(TokenSet tokens, CancellationToken cancellationToken = default);

    /// <summary>Clears the in-memory tokens and the persisted copy.</summary>
    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns an access token that is valid for at least the configured skew, refreshing it first
    /// when required. Returns <c>null</c> when the user is not authenticated.
    /// </summary>
    Task<string?> GetValidAccessTokenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rotates the token pair. Concurrent callers share a single refresh round-trip.
    /// Returns <c>null</c> when the session could not be renewed (tokens are then cleared).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="force">
    /// When <c>true</c> the access token is refreshed even if it has not expired yet (used after a 401).
    /// </param>
    /// <param name="rejectedAccessToken">
    /// Access token that received HTTP 401. When another caller has already rotated the pair, the newer
    /// token is returned instead of forcing another refresh.
    /// </param>
    Task<TokenSet?> RefreshAsync(
        CancellationToken cancellationToken = default,
        bool force = false,
        string? rejectedAccessToken = null);
}
