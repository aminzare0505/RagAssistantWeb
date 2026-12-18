using System.Net;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Authentication;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Tenancy;

public sealed class TenantContextService : ITenantContext, IDisposable
{
    private readonly IClient _client;
    private readonly ITokenStore _tokenStore;
    private readonly IAccessTokenReader _accessTokenReader;
    private readonly TenantSelectionState _selectionState;
    private readonly ILogger<TenantContextService> _logger;
    private readonly LocalizationService _loc;
    private readonly SemaphoreSlim _loadGate = new(1, 1);
    private readonly object _sync = new();

    private IReadOnlyList<UserWorkspaceModel> _workspaces = Array.Empty<UserWorkspaceModel>();
    private UserWorkspaceModel? _activeWorkspace;
    private TenantContextStatus _status = TenantContextStatus.NotLoaded;
    private string? _errorMessage;
    private int _selectionVersion;
    private string? _sessionUserId;
    private bool _disposed;

    public TenantContextService(
        IClient client,
        ITokenStore tokenStore,
        IAccessTokenReader accessTokenReader,
        TenantSelectionState selectionState,
        ILogger<TenantContextService> logger,
        LocalizationService loc)
    {
        _client = client;
        _tokenStore = tokenStore;
        _accessTokenReader = accessTokenReader;
        _selectionState = selectionState;
        _logger = logger;
        _loc = loc;

        _sessionUserId = GetUserId(_tokenStore.CurrentTokens);
        _tokenStore.TokensChanged += OnTokensChanged;
    }

    public event Action? Changed;

    public event Action? ActiveWorkspaceChanged;

    public IReadOnlyList<UserWorkspaceModel> Workspaces
    {
        get
        {
            lock (_sync)
            {
                return _workspaces;
            }
        }
    }

    public UserWorkspaceModel? ActiveWorkspace
    {
        get
        {
            lock (_sync)
            {
                return _activeWorkspace;
            }
        }
    }

    public Guid? ActiveTenantPublicId => _selectionState.ActiveTenantPublicId;

    public TenantContextStatus Status
    {
        get
        {
            lock (_sync)
            {
                return _status;
            }
        }
    }

    public string? ErrorMessage
    {
        get
        {
            lock (_sync)
            {
                return _errorMessage;
            }
        }
    }

    public int SelectionVersion
    {
        get
        {
            lock (_sync)
            {
                return _selectionVersion;
            }
        }
    }

    public async Task<WorkspaceResult> EnsureLoadedAsync(CancellationToken cancellationToken = default)
    {
        if (Status == TenantContextStatus.Loaded)
        {
            return WorkspaceResult.Success();
        }

        return await LoadCoreAsync(force: false, cancellationToken);
    }

    public Task<WorkspaceResult> RefreshAsync(CancellationToken cancellationToken = default)
        => LoadCoreAsync(force: true, cancellationToken);

    public async Task<WorkspaceResult> SelectAsync(
        Guid tenantPublicId,
        CancellationToken cancellationToken = default)
    {
        if (tenantPublicId == Guid.Empty)
        {
            return WorkspaceResult.Failure(_loc["Workspace.Msg.NotAvailable"]);
        }

        if (Status != TenantContextStatus.Loaded)
        {
            var loadResult = await EnsureLoadedAsync(cancellationToken);

            if (!loadResult.Succeeded)
            {
                return loadResult;
            }
        }

        var changed = false;

        lock (_sync)
        {
            var match = _workspaces.FirstOrDefault(workspace =>
                workspace.TenantPublicId == tenantPublicId);

            if (match is null)
            {
                return WorkspaceResult.Failure(_loc["Workspace.Msg.NotAvailable"]);
            }

            if (_selectionState.ActiveTenantPublicId == tenantPublicId)
            {
                _activeWorkspace = match;
                return WorkspaceResult.Success();
            }

            _activeWorkspace = match;
            _selectionState.Set(tenantPublicId);
            _selectionVersion++;
            changed = true;
        }

        if (changed)
        {
            NotifyChanged();
            NotifyActiveWorkspaceChanged();
        }

        return WorkspaceResult.Success();
    }

    public void ClearSelection()
    {
        var changed = false;

        lock (_sync)
        {
            if (_selectionState.ActiveTenantPublicId is null && _activeWorkspace is null)
            {
                return;
            }

            _activeWorkspace = null;
            _selectionState.Set(null);
            _selectionVersion++;
            changed = true;
        }

        if (changed)
        {
            NotifyChanged();
            NotifyActiveWorkspaceChanged();
        }
    }

    private async Task<WorkspaceResult> LoadCoreAsync(bool force, CancellationToken cancellationToken)
    {
        await _loadGate.WaitAsync(cancellationToken);

        try
        {
            if (_disposed)
            {
                return WorkspaceResult.Failure(_loc["Workspace.Msg.Cancelled"]);
            }

            if (!force && Status == TenantContextStatus.Loaded)
            {
                return WorkspaceResult.Success();
            }

            if (_tokenStore.CurrentTokens is null)
            {
                var authMessage = _loc["Workspace.Msg.AuthRequired"];
                SetFailedState(authMessage);
                return WorkspaceResult.Failure(authMessage);
            }

            SetLoadingState();

            try
            {
                var response = await _client.WorkspacesAsync(cancellationToken);

                if (response is null || !response.IsSuccess)
                {
                    var message = MapStatus(
                        response?.StatusCode,
                        response?.Message,
                        _loc["Workspace.Msg.ListFailed"]);

                    SetFailedState(message);
                    return WorkspaceResult.Failure(message);
                }

                var workspaces = (response.Value ?? Array.Empty<UserWorkspaceModel>())
                    .Where(workspace => workspace.TenantPublicId != Guid.Empty)
                    .ToArray();

                ApplyLoaded(workspaces);
                return WorkspaceResult.Success();
            }
            catch (ApiException exception)
            {
                _logger.LogInformation(
                    "Workspace discovery failed with HTTP {StatusCode}.",
                    exception.StatusCode);

                var message = MapStatus(exception.StatusCode, null, _loc["Workspace.Msg.ListFailed"]);
                SetFailedState(message);
                return WorkspaceResult.Failure(message);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                SetNotLoadedState();
                return WorkspaceResult.Failure(_loc["Workspace.Msg.Cancelled"]);
            }
            catch (TaskCanceledException)
            {
                _logger.LogWarning("The workspace discovery request timed out.");
                var message = _loc["Workspace.Msg.Timeout"];
                SetFailedState(message);
                return WorkspaceResult.Failure(message);
            }
            catch (HttpRequestException exception)
            {
                _logger.LogWarning(
                    "The workspace discovery request failed at the transport level: {Error}.",
                    exception.HttpRequestError);

                var message = _loc["Workspace.Msg.NetworkError"];
                SetFailedState(message);
                return WorkspaceResult.Failure(message);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "The workspace discovery request failed unexpectedly.");
                var message = _loc["Workspace.Msg.Unexpected"];
                SetFailedState(message);
                return WorkspaceResult.Failure(message);
            }
        }
        finally
        {
            _loadGate.Release();
        }
    }

    private void ApplyLoaded(IReadOnlyList<UserWorkspaceModel> workspaces)
    {
        var activeChanged = false;

        lock (_sync)
        {
            _workspaces = workspaces;
            _status = TenantContextStatus.Loaded;
            _errorMessage = null;

            var previousId = _selectionState.ActiveTenantPublicId;
            UserWorkspaceModel? next = null;

            if (previousId is Guid id)
            {
                next = workspaces.FirstOrDefault(workspace => workspace.TenantPublicId == id);
            }

            if (next is null && workspaces.Count == 1)
            {
                next = workspaces[0];
            }

            var nextId = next?.TenantPublicId;

            if (previousId != nextId)
            {
                _selectionVersion++;
                activeChanged = true;
            }

            _activeWorkspace = next;
            _selectionState.Set(nextId);
        }

        NotifyChanged();

        if (activeChanged)
        {
            NotifyActiveWorkspaceChanged();
        }
    }

    private void SetLoadingState()
    {
        lock (_sync)
        {
            _status = TenantContextStatus.Loading;
            _errorMessage = null;
        }

        NotifyChanged();
    }

    private void SetFailedState(string message)
    {
        lock (_sync)
        {
            _status = TenantContextStatus.Failed;
            _errorMessage = message;
        }

        NotifyChanged();
    }

    private void SetNotLoadedState()
    {
        lock (_sync)
        {
            if (_status == TenantContextStatus.Loading)
            {
                _status = TenantContextStatus.NotLoaded;
                _errorMessage = null;
            }
        }

        NotifyChanged();
    }

    private void OnTokensChanged()
    {
        if (_disposed)
        {
            return;
        }

        var tokens = _tokenStore.CurrentTokens;

        if (tokens is null)
        {
            _sessionUserId = null;
            ResetState();
            return;
        }

        var userId = GetUserId(tokens);

        if (_sessionUserId is not null
            && !string.Equals(_sessionUserId, userId, StringComparison.Ordinal))
        {
            ResetState();
        }

        _sessionUserId = userId;
    }

    private void ResetState()
    {
        var changed = false;

        lock (_sync)
        {
            var hadState = _workspaces.Count > 0
                           || _activeWorkspace is not null
                           || _selectionState.ActiveTenantPublicId is not null
                           || _status != TenantContextStatus.NotLoaded
                           || _errorMessage is not null;

            _workspaces = Array.Empty<UserWorkspaceModel>();
            _activeWorkspace = null;
            _selectionState.Set(null);
            _status = TenantContextStatus.NotLoaded;
            _errorMessage = null;

            if (hadState)
            {
                _selectionVersion++;
                changed = true;
            }
        }

        if (changed)
        {
            NotifyChanged();
            NotifyActiveWorkspaceChanged();
        }
    }

    private string? GetUserId(TokenSet? tokens)
    {
        if (tokens is null)
        {
            return null;
        }

        try
        {
            var principal = _accessTokenReader.CreatePrincipal(tokens);
            return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private string MapStatus(int? statusCode, string? message, string fallbackMessage)
    {
        return statusCode switch
        {
            (int)HttpStatusCode.BadRequest => FirstMessage(message, _loc["Workspace.Msg.ValidationFailed"]),
            (int)HttpStatusCode.Unauthorized => _loc["Workspace.Msg.SessionExpired"],
            (int)HttpStatusCode.Forbidden => _loc["Workspace.Msg.Forbidden"],
            (int)HttpStatusCode.NotFound => FirstMessage(message, _loc["Workspace.Msg.NotFound"]),
            >= 500 => _loc["Workspace.Msg.ServerError"],
            _ => FirstMessage(message, fallbackMessage),
        };
    }

    private static string FirstMessage(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();

    private void NotifyChanged()
    {
        if (!_disposed)
        {
            Changed?.Invoke();
        }
    }

    private void NotifyActiveWorkspaceChanged()
    {
        if (!_disposed)
        {
            ActiveWorkspaceChanged?.Invoke();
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
