namespace RagAssistant.Web.Documents;

/// <summary>
/// Permission strings emitted by the RagAssistant API for the documents endpoints.
/// </summary>
/// <remarks>
/// Used for UI gating only. The API enforces these permissions on every request and remains the
/// authorization authority.
/// </remarks>
public static class DocumentPermissions
{
    public const string Read = "documents.read";
    public const string Create = "documents.create";
    public const string Update = "documents.update";
    public const string Delete = "documents.delete";
}
