using Microsoft.JSInterop;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Authentication;

namespace RagAssistant.Web.Demo;

public interface IDemoSessionState
{
    bool HasSession { get; }

    bool IsActive { get; }

    bool IsClockExpired { get; }

    DateTimeOffset? IssuedAtUtc { get; }

    DateTimeOffset? ExpiresAtUtc { get; }

    DateTimeOffset? LastActivityAtUtc { get; }

    DateTimeOffset? ClosedAtUtc { get; }

    int? Status { get; }

    DemoEndReason EndReason { get; }

    int SessionVersion { get; }

    int Revision { get; }

    event Action? Changed;

    event Action? SessionChanged;

    event Action? SessionEnded;

    Task EnsureRestoredAsync(CancellationToken cancellationToken = default);

    Task<string?> GetTokenAsync(CancellationToken cancellationToken = default);

    Task SetSessionAsync(
        string token,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);

    Task<bool> ApplyStatusAsync(DemoSessionStatusModel status, CancellationToken cancellationToken = default);

    Task MarkEndedAsync(DemoEndReason reason, CancellationToken cancellationToken = default);

    Task ClearAsync(DemoEndReason reason = DemoEndReason.Exited, CancellationToken cancellationToken = default);
}

public sealed class DemoSessionState : IDemoSessionState, IDisposable
{
    private readonly DemoSessionPersistence _persistence;
    private readonly ITokenStore _tokenStore;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DemoSessionState> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _sync = new();

    private string? _token;
    private DateTimeOffset? _issuedAtUtc;
    private DateTimeOffset? _expiresAtUtc;
    private DateTimeOffset? _lastActivityAtUtc;
    private DateTimeOffset? _closedAtUtc;
    private int? _status;
    private bool _isActive;
    private DemoEndReason _endReason = DemoEndReason.None;
    private int _sessionVersion;
    private int _revision;
    private bool _restored;
    private bool _disposed;

    public DemoSessionState(
        DemoSessionPersistence persistence,
        ITokenStore tokenStore,
        TimeProvider timeProvider,
        ILogger<DemoSessionState>? logger = null)
    {
        _persistence = persistence;
        _tokenStore = tokenStore;
        _timeProvider = timeProvider;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<DemoSessionState>.Instance;

        _tokenStore.TokensChanged += HandleTokensChanged;
    }

    public event Action? Changed;

    public event Action? SessionChanged;

    public event Action? SessionEnded;

    public bool HasSession
    {
        get
        {
            lock (_sync)
            {
                return _token is not null;
            }
        }
    }

    public bool IsActive
    {
        get
        {
            lock (_sync)
            {
                return _token is not null && _isActive;
            }
        }
    }

    public bool IsClockExpired
    {
        get
        {
            lock (_sync)
            {
                return _expiresAtUtc is { } expires && _timeProvider.GetUtcNow() >= expires;
            }
        }
    }

    public DateTimeOffset? IssuedAtUtc
    {
        get
        {
            lock (_sync)
            {
                return _issuedAtUtc;
            }
        }
    }

    public DateTimeOffset? ExpiresAtUtc
    {
        get
        {
            lock (_sync)
            {
                return _expiresAtUtc;
            }
        }
    }

    public DateTimeOffset? LastActivityAtUtc
    {
        get
        {
            lock (_sync)
            {
                return _lastActivityAtUtc;
            }
        }
    }

    public DateTimeOffset? ClosedAtUtc
    {
        get
        {
            lock (_sync)
            {
                return _closedAtUtc;
            }
        }
    }

    public int? Status
    {
        get
        {
            lock (_sync)
            {
                return _status;
            }
        }
    }

    public DemoEndReason EndReason
    {
        get
        {
            lock (_sync)
            {
                return _endReason;
            }
        }
    }

    public int SessionVersion
    {
        get
        {
            lock (_sync)
            {
                return _sessionVersion;
            }
        }
    }

    public int Revision
    {
        get
        {
            lock (_sync)
            {
                return _revision;
            }
        }
    }

    public async Task EnsureRestoredAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            if (_restored || _disposed)
            {
                return;
            }
        }

        await _gate.WaitAsync(cancellationToken);

        try
        {
            lock (_sync)
            {
                if (_restored || _disposed)
                {
                    return;
                }
            }

            DemoPersistedSession? stored = null;

            try
            {
                stored = await _persistence.GetAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is InvalidOperationException or JSException or JSDisconnectedException)
            {
                // JavaScript interop is not available during static prerendering or after the circuit closed.
                _logger.LogDebug("The demo session could not be restored from browser storage.");
                return;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "The demo session could not be restored from browser storage.");
            }

            var loaded = false;
            var hadInactiveStoredCopy = false;

            lock (_sync)
            {
                if (_token is null
                    && stored is not null
                    && !string.IsNullOrWhiteSpace(stored.Token)
                    && stored.IsActive)
                {
                    _token = stored.Token;
                    _issuedAtUtc = stored.IssuedAtUtc;
                    _expiresAtUtc = stored.ExpiresAtUtc;
                    _lastActivityAtUtc = stored.LastActivityAtUtc;
                    _closedAtUtc = stored.ClosedAtUtc;
                    _status = stored.Status > 0 ? stored.Status : null;
                    _isActive = true;
                    _endReason = DemoEndReason.None;
                    _revision++;
                    loaded = true;
                }
                else if (stored is not null && !stored.IsActive)
                {
                    hadInactiveStoredCopy = true;
                }

                _restored = true;
            }

            if (hadInactiveStoredCopy)
            {
                await TryDeletePersistedAsync(cancellationToken);
                return;
            }

            if (loaded)
            {
                var tokens = await _tokenStore.GetAsync(cancellationToken);

                if (tokens is not null)
                {
                    // An authenticated session must never reuse a persisted guest demo token.
                    await ClearCoreAsync(DemoEndReason.SignedIn, deletePersistence: true, cancellationToken);
                    Notify(changed: true, sessionChanged: true, sessionEnded: false);
                    return;
                }

                Notify(changed: true, sessionChanged: false, sessionEnded: false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string?> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        await EnsureRestoredAsync(cancellationToken);

        if (_tokenStore.CurrentTokens is not null)
        {
            return null;
        }

        lock (_sync)
        {
            return _token;
        }
    }

    public async Task SetSessionAsync(
        string token,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("A demo session token is required.", nameof(token));
        }

        await _gate.WaitAsync(cancellationToken);

        try
        {
            if (_disposed)
            {
                return;
            }

            lock (_sync)
            {
                _token = token;
                _issuedAtUtc = issuedAtUtc;
                _expiresAtUtc = expiresAtUtc;
                _lastActivityAtUtc = null;
                _closedAtUtc = null;
                _status = null;
                _isActive = true;
                _endReason = DemoEndReason.None;
                _sessionVersion++;
                _revision++;
            }

            var persisted = new DemoPersistedSession(
                token,
                issuedAtUtc,
                expiresAtUtc,
                0,
                true,
                null,
                null);

            await TryPersistAsync(persisted, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }

        Notify(changed: true, sessionChanged: true, sessionEnded: false);
    }

    public async Task<bool> ApplyStatusAsync(
        DemoSessionStatusModel status,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(status);

        await _gate.WaitAsync(cancellationToken);

        try
        {
            if (_disposed)
            {
                return false;
            }

            var isActive = false;
            var changed = false;
            var sessionChanged = false;
            var sessionEnded = false;
            DemoPersistedSession? persisted = null;
            var deletePersistence = false;

            lock (_sync)
            {
                if (_token is null)
                {
                    return false;
                }

                if (status.IsActive)
                {
                    _issuedAtUtc = status.IssuedAtUtc;
                    _expiresAtUtc = status.ExpiresAtUtc;
                    _closedAtUtc = status.ClosedAtUtc;
                    _lastActivityAtUtc = status.LastActivityAtUtc;
                    _status = (int)status.Status;
                    _isActive = true;
                    _endReason = DemoEndReason.None;
                    _revision++;
                    changed = true;
                    isActive = true;

                    persisted = new DemoPersistedSession(
                        _token,
                        status.IssuedAtUtc,
                        status.ExpiresAtUtc,
                        (int)status.Status,
                        true,
                        status.ClosedAtUtc,
                        status.LastActivityAtUtc);
                }
                else
                {
                    var now = _timeProvider.GetUtcNow();
                    var reason = status.ExpiresAtUtc <= now || (_expiresAtUtc is { } expires && expires <= now)
                        ? DemoEndReason.Expired
                        : DemoEndReason.Ended;

                    ResetMemoryLocked(reason);
                    changed = true;
                    sessionChanged = true;
                    sessionEnded = true;
                    deletePersistence = true;
                }
            }

            if (deletePersistence)
            {
                await TryDeletePersistedAsync(cancellationToken);
            }
            else if (persisted is not null)
            {
                await TryPersistAsync(persisted, cancellationToken);
            }

            Notify(changed, sessionChanged, sessionEnded);
            return isActive;
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task MarkEndedAsync(DemoEndReason reason, CancellationToken cancellationToken = default)
        => ClearInternalAsync(reason, cancellationToken);

    public Task ClearAsync(DemoEndReason reason = DemoEndReason.Exited, CancellationToken cancellationToken = default)
        => ClearInternalAsync(reason, cancellationToken);

    private async Task ClearInternalAsync(DemoEndReason reason, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);

        try
        {
            if (_disposed)
            {
                return;
            }

            var hadSession = await ClearCoreAsync(reason, deletePersistence: true, cancellationToken);
            Notify(changed: true, sessionChanged: hadSession, sessionEnded: hadSession && reason != DemoEndReason.SignedIn);
        }
        finally
        {
            _gate.Release();
        }
    }

    private (bool HadSession, bool Changed) ResetMemoryLocked(DemoEndReason reason)
    {
        var hadSession = _token is not null || _isActive;
        var changed = hadSession
                      || _endReason != reason
                      || _status is not null
                      || _issuedAtUtc is not null
                      || _expiresAtUtc is not null;

        _token = null;
        _issuedAtUtc = null;
        _expiresAtUtc = null;
        _lastActivityAtUtc = null;
        _closedAtUtc = null;
        _status = null;
        _isActive = false;

        if (reason != DemoEndReason.None)
        {
            _endReason = reason;
        }

        if (hadSession)
        {
            _sessionVersion++;
        }

        if (changed)
        {
            _revision++;
        }

        return (hadSession, changed);
    }

    private async Task<bool> ClearCoreAsync(
        DemoEndReason reason,
        bool deletePersistence,
        CancellationToken cancellationToken)
    {
        bool hadSession;

        lock (_sync)
        {
            var result = ResetMemoryLocked(reason);
            hadSession = result.HadSession;
        }

        if (deletePersistence)
        {
            await TryDeletePersistedAsync(cancellationToken);
        }

        return hadSession;
    }

    private async Task TryPersistAsync(DemoPersistedSession session, CancellationToken cancellationToken)
    {
        try
        {
            await _persistence.SetAsync(session, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidOperationException or JSException or JSDisconnectedException)
        {
            _logger.LogDebug("The demo session could not be persisted; it remains valid for this circuit only.");
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The demo session could not be persisted to browser storage.");
        }
    }

    private async Task TryDeletePersistedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _persistence.ClearAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidOperationException or JSException or JSDisconnectedException)
        {
            _logger.LogDebug("The persisted demo session could not be removed from browser storage.");
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "The persisted demo session could not be removed from browser storage.");
        }
    }

    private void HandleTokensChanged()
    {
        if (_disposed)
        {
            return;
        }

        var hasAuthenticationTokens = _tokenStore.CurrentTokens is not null;

        lock (_sync)
        {
            // When authenticated tokens appear, also remove any persisted guest token even if
            // this circuit has not restored it yet, so it can never be reused later.
            if (_token is null && !hasAuthenticationTokens)
            {
                return;
            }
        }

        _ = ClearForTokenChangeAsync();
    }

    private async Task ClearForTokenChangeAsync()
    {
        try
        {
            await ClearAsync(DemoEndReason.SignedIn);
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "The demo session could not be cleared after an authentication change.");
        }
    }

    private void Notify(bool changed, bool sessionChanged, bool sessionEnded)
    {
        if (_disposed)
        {
            return;
        }

        if (changed)
        {
            Changed?.Invoke();
        }

        if (sessionChanged)
        {
            SessionChanged?.Invoke();
        }

        if (sessionEnded)
        {
            SessionEnded?.Invoke();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tokenStore.TokensChanged -= HandleTokensChanged;
        _gate.Dispose();
    }
}
