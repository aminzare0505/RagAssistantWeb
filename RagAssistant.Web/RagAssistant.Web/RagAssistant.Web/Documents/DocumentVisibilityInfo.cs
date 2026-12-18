using RagAssistant.Client.Generated;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Documents;

public static class DocumentVisibilityInfo
{
    public const int PrivateValue = 1;
    public const int OrganizationValue = 2;

    public static bool IsValid(int value)
        => value is PrivateValue or OrganizationValue;

    public static bool TryFromValue(int value, out DocumentVisibility visibility)
    {
        if (IsValid(value))
        {
            visibility = (DocumentVisibility)value;
            return true;
        }

        visibility = (DocumentVisibility)PrivateValue;
        return false;
    }

    public static DocumentVisibility Effective(DocumentVisibility visibility)
        => (int)visibility == OrganizationValue
            ? (DocumentVisibility)OrganizationValue
            : (DocumentVisibility)PrivateValue;

    public static string Label(DocumentVisibility visibility, LocalizationService loc)
        => (int)visibility == OrganizationValue
            ? loc["Doc.UI.VisibilityOrganization"]
            : loc["Doc.UI.VisibilityPrivate"];

    public static string Description(DocumentVisibility visibility, LocalizationService loc)
        => (int)visibility == OrganizationValue
            ? loc["Doc.UI.VisibilityOrganizationDescription"]
            : loc["Doc.UI.VisibilityPrivateDescription"];

    public static string CssClass(DocumentVisibility visibility)
        => (int)visibility == OrganizationValue ? "is-organization" : "is-private";
}
