using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Account;

public interface ISubscriptionService
{
    Task<AccountResult<IReadOnlyList<PlanCatalogItemModel>>> GetPlansAsync(
        CancellationToken cancellationToken = default);

    Task<AccountResult<CurrentSubscriptionModel>> GetSubscriptionAsync(
        CancellationToken cancellationToken = default);

    Task<AccountResult<PurchaseModel>> PurchaseAsync(
        string planCode,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default);

    Task<AccountResult<PurchaseModel>> GetPurchaseAsync(
        Guid purchaseId,
        CancellationToken cancellationToken = default);
}
