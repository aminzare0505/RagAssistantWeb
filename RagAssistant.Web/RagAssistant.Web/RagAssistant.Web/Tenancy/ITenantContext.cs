using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Tenancy;

public interface ITenantContext
{
    event Action? Changed;

    event Action? ActiveWorkspaceChanged;

    IReadOnlyList<UserWorkspaceModel> Workspaces { get; }

    UserWorkspaceModel? ActiveWorkspace { get; }

    Guid? ActiveTenantPublicId { get; }

    TenantContextStatus Status { get; }

    string? ErrorMessage { get; }

    int SelectionVersion { get; }

    Task<WorkspaceResult> EnsureLoadedAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceResult> RefreshAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceResult> SelectAsync(Guid tenantPublicId, CancellationToken cancellationToken = default);

    void ClearSelection();
}
