using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Account;

public interface IAccountService
{
    Task<AccountResult<UserWorkspaceModel>> CreateOrganizationAsync(
        string name,
        CancellationToken cancellationToken = default);
}
