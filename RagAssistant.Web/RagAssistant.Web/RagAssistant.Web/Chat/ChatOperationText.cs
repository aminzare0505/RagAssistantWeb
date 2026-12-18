using RagAssistant.Web.Localization;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Localized text for the chat operation selector and its selected-document companion.
/// </summary>
public static class ChatOperationText
{
    public const string Persian = LocalizationService.Persian;
    public const string English = LocalizationService.English;

    /// <summary>Label of the selector itself ("Operation" / "عملیات").</summary>
    public static string SectionLabel(LocalizationService loc) => loc["Chat.Operation.SectionLabel"];

    /// <summary>Short option label, shown inside the selector and in the header pill.</summary>
    public static string Label(ChatOperationChoice choice, LocalizationService loc) => choice switch
    {
        ChatOperationChoice.QuestionAnswering => loc["Chat.Operation.QaLabel"],
        ChatOperationChoice.Summarization => loc["Chat.Operation.SummarizationLabel"],
        ChatOperationChoice.DocumentAnalysis => loc["Chat.Operation.DocumentAnalysisLabel"],
        ChatOperationChoice.KeyPointsExtraction => loc["Chat.Operation.KeyPointsLabel"],
        _ => loc["Chat.Operation.AutoLabel"],
    };

    /// <summary>One-line description, used as the visible hint and the option tooltip.</summary>
    public static string Description(ChatOperationChoice choice, LocalizationService loc) => choice switch
    {
        ChatOperationChoice.QuestionAnswering => loc["Chat.Operation.QaDesc"],
        ChatOperationChoice.Summarization => loc["Chat.Operation.SummarizationDesc"],
        ChatOperationChoice.DocumentAnalysis => loc["Chat.Operation.DocumentAnalysisDesc"],
        ChatOperationChoice.KeyPointsExtraction => loc["Chat.Operation.KeyPointsDesc"],
        _ => loc["Chat.Operation.AutoDesc"],
    };

    /// <summary>Advisory shown when a document operation is picked without a selected document.</summary>
    public static string MissingDocumentsHint(LocalizationService loc)
        => loc["Chat.Operation.MissingDocumentsHint"];

    /// <summary>Shown when the backend routes the operation but has not implemented it yet (HTTP 501).</summary>
    public static string Unavailable(LocalizationService loc)
        => loc["Chat.Msg.OperationUnavailable"];
}
