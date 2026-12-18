namespace RagAssistant.Web.Tenancy;

public sealed class TenantContextRequiredException : InvalidOperationException
{
    public TenantContextRequiredException()
        : base("A workspace must be selected before calling a tenant-scoped API.")
    {
    }
}
