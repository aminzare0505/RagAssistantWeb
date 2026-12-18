using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Tenancy;

public static class WorkspaceDisplay
{
    public static string Name(UserWorkspaceModel workspace, LocalizationService loc)
        => string.IsNullOrWhiteSpace(workspace.Name)
            ? loc["Workspace.UI.Unnamed"]
            : workspace.Name.Trim();

    public static string TypeLabel(UserWorkspaceModel workspace, LocalizationService loc)
        => (int)workspace.TenantType switch
        {
            1 => loc["Workspace.UI.TypePersonal"],
            2 => loc["Workspace.UI.TypeOrganization"],
            3 => loc["Workspace.UI.TypeDemo"],
            _ => loc["Workspace.UI.TypeUnknown"],
        };
}
