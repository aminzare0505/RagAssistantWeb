namespace RagAssistant.Web.Tenancy;

public interface ITenantSelection
{
    Guid? ActiveTenantPublicId { get; }
}
