namespace RagAssistant.Web.Tenancy;

public sealed class TenantSelectionState : ITenantSelection
{
    private readonly object _sync = new();
    private Guid? _activeTenantPublicId;

    public Guid? ActiveTenantPublicId
    {
        get
        {
            lock (_sync)
            {
                return _activeTenantPublicId;
            }
        }
    }

    internal void Set(Guid? tenantPublicId)
    {
        lock (_sync)
        {
            _activeTenantPublicId = tenantPublicId;
        }
    }
}
