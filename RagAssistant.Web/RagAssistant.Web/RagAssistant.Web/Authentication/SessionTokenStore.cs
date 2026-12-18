using Microsoft.Extensions.Logging.Abstractions;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Scoped (per-circuit) token store: keeps the tokens in server memory, mirrors them to the
/// persistence adapter and performs single-flight refresh-token rotation.
/// </summary>
public sealed class SessionTokenStore : ITokenStore
{
    /// <summary>
    /// A token that expires within this window is treated as expired so that requests are not sent
    /// with a token that is about to lapse.
    /// </summary>
    public static readonly TimeSpan ExpirySkew = TimeSpan.FromSeconds(60);

    private readonly ITokenPersistence _persistence;
    private readonly IRefreshTokenApi _refreshTokenApi;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SessionTokenStore> _logger;

    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    private TokenSet? _tokens;
    private bool _restored;

    public SessionTokenStore(
        ITokenPersistence persistence,
        IRefreshTokenApi refreshTokenApi,
        TimeProvider timeProvider,
        ILogger<SessionTokenStore>? logger = null)
    {
        _persistence = persistence;
        _refreshTokenApi = refreshTokenApi;
        _timeProvider = timeProvider;
        _logger = logger ?? NullLogger<SessionTokenStore>.Instance;
    }

    public event Action? TokensChanged;

    public TokenSet? CurrentTokens => _tokens;

    public async Task RestoreAsync(CancellationToken cancellationToken = default)
    {
        if (_restored)
        {
            return;
        }

        try
        {
            var stored = await _persistence.GetAsync(cancellationToken);

            if (stored is not null)
            {
                if (stored.IsRefreshTokenExpired(_timeProvider.GetUtcNow()))
                {
                    // The refresh token already lapsed: drop the persisted copy instead of
                    // restoring a session that cannot be renewed.
                    await _persistence.ClearAsync(cancellationToken);
                }
                else
                {
                    _tokens = stored;
                }
            }
        }
        catch (Exception ex)
        {
            // Browser storage may be unavailable (JS interop not ready, disabled storage, ...).
            // A failure to restore must never break the app; the user simply signs in again.
            _logger.LogWarning(ex, "The authentication session could not be restored from browser storage.");
        }
        finally
        {
            _restored = true;
        }
    }

    public async Task<TokenSet?> GetAsync(CancellationToken cancellationToken = default)
    {
        await RestoreAsync(cancellationToken);
        return _tokens;
    }

    public async Task SetAsync(TokenSet tokens, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        await RestoreAsync(cancellationToken);

        _tokens = tokens;
        await PersistAsync(tokens, cancellationToken);
        TokensChanged?.Invoke();
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _refreshGate.WaitAsync(cancellationToken);
        try
        {
            await ClearCoreAsync(cancellationToken);
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    public async Task<string?> GetValidAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var tokens = await GetAsync(cancellationToken);

        if (tokens is null || string.IsNullOrWhiteSpace(tokens.AccessToken))
        {
            return null;
        }

        if (!tokens.IsAccessTokenExpired(_timeProvider.GetUtcNow(), ExpirySkew))
        {
            return tokens.AccessToken;
        }

        var refreshed = await RefreshAsync(cancellationToken);
        return refreshed?.AccessToken;
    }

    public async Task<TokenSet?> RefreshAsync(
        CancellationToken cancellationToken = default,
        bool force = false,
        string? rejectedAccessToken = null)
    {
        var observed = await GetAsync(cancellationToken);

        if (observed is null)
        {
            return null;
        }

        await _refreshGate.WaitAsync(cancellationToken);

        try
        {
            var current = _tokens;

            if (current is null)
            {
                return null;
            }

            var now = _timeProvider.GetUtcNow();

            // Another caller already rotated the pair while we were waiting for the gate.
            if (!ReferenceEquals(current, observed)
                && !current.IsAccessTokenExpired(now, ExpirySkew))
            {
                return current;
            }

            if (!string.IsNullOrWhiteSpace(rejectedAccessToken)
                && !string.Equals(current.AccessToken, rejectedAccessToken, StringComparison.Ordinal)
                && !current.IsAccessTokenExpired(now, ExpirySkew))
            {
                return current;
            }

            // Nothing to do unless the caller explicitly asks for a forced rotation (HTTP 401).
            if (!force && !current.IsAccessTokenExpired(now, ExpirySkew))
            {
                return current;
            }

            if (current.IsRefreshTokenExpired(now))
            {
                _logger.LogInformation("The refresh token expired; the session is cleared.");
                await ClearCoreAsync(cancellationToken);
                return null;
            }

            if (string.IsNullOrWhiteSpace(current.RefreshToken))
            {
                await ClearCoreAsync(cancellationToken);
                return null;
            }

            var refreshed = await _refreshTokenApi.RefreshAsync(current.RefreshToken, cancellationToken);

            if (refreshed is null)
            {
                _logger.LogInformation("The refresh-token request was rejected; the session is cleared.");
                await ClearCoreAsync(cancellationToken);
                return null;
            }

            _tokens = refreshed;
            await PersistAsync(refreshed, cancellationToken);
            TokensChanged?.Invoke();
            return refreshed;
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private async Task ClearCoreAsync(CancellationToken cancellationToken)
    {
        if (_tokens is null)
        {
            // Still make sure a stale persisted copy cannot resurrect the session later on.
            await TryDeletePersistedAsync(cancellationToken);
            return;
        }

        _tokens = null;

        await TryDeletePersistedAsync(cancellationToken);
        TokensChanged?.Invoke();
    }

    private async Task PersistAsync(TokenSet tokens, CancellationToken cancellationToken)
    {
        try
        {
            await _persistence.SetAsync(tokens, cancellationToken);
        }
        catch (Exception ex)
        {
            // The in-memory session stays valid for the lifetime of the circuit.
            _logger.LogWarning(ex, "The authentication session could not be persisted to browser storage.");
        }
    }

    private async Task TryDeletePersistedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _persistence.ClearAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "The persisted authentication session could not be removed.");
        }
    }
}
