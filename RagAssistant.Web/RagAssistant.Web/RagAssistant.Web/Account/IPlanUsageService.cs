using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Account;

public interface IPlanUsageService
{
    Task<AccountResult<EffectiveLimitsModel>> GetLimitsAsync(
        CancellationToken cancellationToken = default);

    Task<AccountResult<TenantUsageModel>> GetUsageAsync(
        CancellationToken cancellationToken = default);
}
