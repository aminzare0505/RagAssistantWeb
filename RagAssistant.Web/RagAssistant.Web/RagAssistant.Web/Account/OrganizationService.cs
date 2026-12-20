using System.Net;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;
using RagAssistant.Web.Tenancy;

namespace RagAssistant.Web.Account;

public sealed class OrganizationService : IOrganizationService
{
    private readonly IClient _client;
    private readonly ILogger<OrganizationService> _logger;
    private readonly LocalizationService _loc;

    public OrganizationService(IClient client, ILogger<OrganizationService> logger, LocalizationService loc)
    {
        _client = client;
        _logger = logger;
        _loc = loc;
    }

    public Task<AccountResult<IReadOnlyList<TenantMemberModel>>> GetMembersAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.MembersGETAsync(token);

                if (response is null || !response.IsSuccess)
                {
                    return AccountApiResults.MapFailure<IReadOnlyList<TenantMemberModel>>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Org.Msg.MembersLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                IReadOnlyList<TenantMemberModel> members = response.Value?.ToArray() ?? [];
                return AccountResult<IReadOnlyList<TenantMemberModel>>.Success(members, response.Message);
            },
            _loc["Org.Msg.MembersLoadFailed"],
            cancellationToken);

    public Task<AccountResult<TenantMemberModel>> AddMemberAsync(
        long userId,
        IReadOnlyCollection<long>? roleIds,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
        {
            return Task.FromResult(AccountResult<TenantMemberModel>.Failure(_loc["Org.Msg.UserIdInvalid"]));
        }

        var roleIdList = roleIds?.Where(id => id > 0).Distinct().ToList();

        if (roleIds is { Count: > 0 } && roleIdList is not { Count: > 0 })
        {
            return Task.FromResult(AccountResult<TenantMemberModel>.Failure(_loc["Org.Msg.RoleInvalid"]));
        }

        var request = new AddTenantMemberRequest { UserId = userId };

        if (roleIdList is { Count: > 0 })
        {
            request.RoleIds = roleIdList;
        }

        return ExecuteAsync(
            async token =>
            {
                var response = await _client.MembersPOSTAsync(request, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<TenantMemberModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Org.Msg.AddMemberFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<TenantMemberModel>.Success(response.Value, response.Message);
            },
            _loc["Org.Msg.AddMemberFailed"],
            cancellationToken);
    }

    public Task<AccountResult<TenantMemberModel>> UpdateRolesAsync(
        long membershipId,
        IReadOnlyCollection<long> roleIds,
        CancellationToken cancellationToken = default)
    {
        if (membershipId <= 0)
        {
            return Task.FromResult(AccountResult<TenantMemberModel>.Failure(_loc["Org.Msg.MemberNotFound"]));
        }

        var roleIdList = roleIds?.Where(id => id > 0).Distinct().ToList();

        if (roleIdList is not { Count: > 0 } || roleIds is null || roleIds.Count != roleIdList.Count)
        {
            return Task.FromResult(AccountResult<TenantMemberModel>.Failure(_loc["Org.Msg.RoleRequired"]));
        }

        return ExecuteAsync(
            async token =>
            {
                var response = await _client.RolesPUT2Async(
                    membershipId,
                    new ReplaceMemberRolesRequest { RoleIds = roleIdList },
                    token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<TenantMemberModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Org.Msg.UpdateRolesFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<TenantMemberModel>.Success(response.Value, response.Message);
            },
            _loc["Org.Msg.UpdateRolesFailed"],
            cancellationToken);
    }

    public Task<AccountResult<TenantMemberModel>> RemoveMemberAsync(
        long membershipId,
        CancellationToken cancellationToken = default)
    {
        if (membershipId <= 0)
        {
            return Task.FromResult(AccountResult<TenantMemberModel>.Failure(_loc["Org.Msg.MemberNotFound"]));
        }

        return ExecuteAsync(
            async token =>
            {
                var response = await _client.MembersDELETEAsync(membershipId, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<TenantMemberModel>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Org.Msg.RemoveMemberFailed"],
                        _loc,
                        response?.Quota);
                }

                return AccountResult<TenantMemberModel>.Success(response.Value, response.Message);
            },
            _loc["Org.Msg.RemoveMemberFailed"],
            cancellationToken);
    }

    public Task<AccountResult<IReadOnlyList<RoleModel>>> GetAssignableRolesAsync(
        CancellationToken cancellationToken = default)
        => ExecuteAsync(
            async token =>
            {
                var response = await _client.RolesGETAsync(
                    page: 1,
                    pageSize: 100,
                    search: null,
                    isSystem: null,
                    isActive: true,
                    cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return AccountApiResults.MapFailure<IReadOnlyList<RoleModel>>(
                        response?.StatusCode,
                        response?.Message,
                        AccountApiResults.ToErrors(response?.Errors),
                        _loc["Org.Msg.RolesLoadFailed"],
                        _loc,
                        response?.Quota);
                }

                IReadOnlyList<RoleModel> roles = (response.Value.Items ?? [])
                    .Where(role => role.IsActive && IsAssignable(role))
                    .OrderBy(role => RoleOrder(role))
                    .ThenBy(role => role.Name, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                return AccountResult<IReadOnlyList<RoleModel>>.Success(roles, response.Message);
            },
            _loc["Org.Msg.RolesLoadFailed"],
            cancellationToken);

    private async Task<AccountResult<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<AccountResult<T>>> action,
        string fallbackMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action(cancellationToken);
        }
        catch (ApiException exception)
        {
            var (message, errors) = AccountApiResults.Extract(exception);
            var quota = QuotaExceededParser.FromApiException(exception);

            if (exception.StatusCode != (int)HttpStatusCode.Unauthorized)
            {
                _logger.LogInformation(
                    "An organization request failed with HTTP {StatusCode}.",
                    exception.StatusCode);
            }

            return AccountApiResults.MapFailure<T>(
                exception.StatusCode,
                message,
                errors,
                fallbackMessage,
                _loc,
                quota);
        }
        catch (TenantContextRequiredException)
        {
            return AccountResult<T>.Failure(_loc["Workspace.Msg.SelectionRequired"]);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return AccountResult<T>.Failure(_loc["Account.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            return AccountResult<T>.Failure(_loc["Account.Msg.Timeout"]);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "An organization request failed at the transport level: {Error}.",
                exception.HttpRequestError);

            return AccountResult<T>.Failure(_loc["Account.Msg.NetworkError"]);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "An organization request failed unexpectedly.");
            return AccountResult<T>.Failure(_loc["Account.Msg.Unexpected"]);
        }
    }

    private static bool IsAssignable(RoleModel role)
    {
        var name = role.Name?.Trim();

        if (string.Equals(name, "admin", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var allowedSystem = string.Equals(name, WorkspaceRoles.DefaultUser, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(name, WorkspaceRoles.OrganizationOwner, StringComparison.OrdinalIgnoreCase);

        return !role.IsSystem || allowedSystem;
    }

    private static int RoleOrder(RoleModel role)
    {
        var name = role.Name?.Trim();

        if (string.Equals(name, WorkspaceRoles.OrganizationOwner, StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (string.Equals(name, WorkspaceRoles.DefaultUser, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return 2;
    }
}

