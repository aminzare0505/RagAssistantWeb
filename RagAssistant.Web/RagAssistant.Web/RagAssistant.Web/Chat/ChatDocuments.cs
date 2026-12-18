using RagAssistant.Client.Generated;
using RagAssistant.Web.Documents;
using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Presentation rules for the documents that can be attached to a chat request.
/// </summary>
/// <remarks>
/// Only documents that finished indexing (<c>FileStatus</c> 2 and 5) are offered, because those are
/// the ones the existing retrieval pipeline can search. The document list itself always comes from
/// <c>DocumentsGET</c>, which the API already restricts to the authenticated user's own documents,
/// so the picker never widens access.
/// </remarks>
public static class ChatDocuments
{
    public const int IndexedStatus = 2;
    public const int ProcessedStatus = 5;

    /// <summary>True when the document is indexed/processed and can therefore be retrieved.</summary>
    public static bool IsRetrievable(DocumentDto document)
        => document is not null
           && document.Id > 0
           && (int)document.Status is IndexedStatus or ProcessedStatus;

    /// <summary>Filters an API page down to the documents the picker may show.</summary>
    public static IReadOnlyList<DocumentDto> Retrievable(IEnumerable<DocumentDto>? documents)
        => documents is null ? [] : documents.Where(IsRetrievable).ToList();

    /// <summary>Display name for a document, falling back to its id (locale of the chat page).</summary>
    public static string DisplayName(DocumentDto document, LocalizationService loc)
        => string.IsNullOrWhiteSpace(document.FileName) ? loc["Chat.DocumentFallback", document.Id] : document.FileName!.Trim();

    /// <summary>Short file type badge (PDF, DOC, …) taken from the existing projection.</summary>
    public static string TypeLabel(DocumentDto document) => DocumentTypeInfo.From(document.Type).ShortLabel;

    /// <summary>Status label for the statuses the picker can show.</summary>
    public static string StatusLabel(DocumentDto document, LocalizationService loc) => (int)document.Status switch
    {
        IndexedStatus => loc["Chat.Status.Indexed"],
        ProcessedStatus => loc["Chat.Status.Processed"],
        _ => loc["Chat.Status.Unavailable"],
    };

    public static string VisibilityLabel(DocumentDto document, LocalizationService loc)
        => DocumentVisibilityInfo.Label(DocumentVisibilityInfo.Effective(document.Visibility), loc);

    public static string VisibilityCssClass(DocumentDto document)
        => DocumentVisibilityInfo.CssClass(DocumentVisibilityInfo.Effective(document.Visibility));
}
