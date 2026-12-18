using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Tenancy;

public static class WorkspaceRoles
{
    public const string OrganizationOwner = "organization_owner";
    public const string DefaultUser = "user";

    public static bool IsOrganization(UserWorkspaceModel? workspace)
        => workspace is not null
           && !workspace.IsPersonal
           && (int)workspace.TenantType == 2;

    public static bool HasRole(UserWorkspaceModel? workspace, string roleName)
        => workspace?.Roles?.Any(role =>
            !string.IsNullOrWhiteSpace(role)
            && string.Equals(role.Trim(), roleName, StringComparison.OrdinalIgnoreCase)) == true;

    public static bool CanManageMembers(UserWorkspaceModel? workspace)
        => IsOrganization(workspace) && HasRole(workspace, OrganizationOwner);
}
