using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Account;

public interface IOrganizationService
{
    Task<AccountResult<IReadOnlyList<TenantMemberModel>>> GetMembersAsync(
        CancellationToken cancellationToken = default);

    Task<AccountResult<TenantMemberModel>> AddMemberAsync(
        long userId,
        IReadOnlyCollection<long>? roleIds,
        CancellationToken cancellationToken = default);

    Task<AccountResult<TenantMemberModel>> UpdateRolesAsync(
        long membershipId,
        IReadOnlyCollection<long> roleIds,
        CancellationToken cancellationToken = default);

    Task<AccountResult<TenantMemberModel>> RemoveMemberAsync(
        long membershipId,
        CancellationToken cancellationToken = default);

    Task<AccountResult<IReadOnlyList<RoleModel>>> GetAssignableRolesAsync(
        CancellationToken cancellationToken = default);
}
