namespace RagAssistant.Web.Chat;

/// <summary>
/// Persian and English text for the operation selector and its selected-document companion.
/// </summary>
/// <remarks>
/// The chat surface stores its user-facing strings in static text classes (see
/// <see cref="ChatMessages"/>) so they can be moved behind an <c>IStringLocalizer</c> later. This
/// class follows the same pattern and adds the English set the selector needs: the language is the
/// language of the page (<c>fa</c> for the Persian, RTL chat page), and the direction is derived
/// from it instead of introducing a second theme/locale mechanism.
/// </remarks>
public static class ChatOperationText
{
    public const string Persian = "fa";
    public const string English = "en";

    /// <summary>True for the Persian (and therefore RTL) surface, which is the product default.</summary>
    public static bool IsPersian(string? language)
        => !string.Equals(Normalize(language), English, StringComparison.OrdinalIgnoreCase);

    /// <summary>Text direction for a language code; Persian is RTL, English is LTR.</summary>
    public static string Direction(string? language) => IsPersian(language) ? "rtl" : "ltr";

    /// <summary>Label of the selector itself ("Operation" / "عملیات").</summary>
    public static string SectionLabel(string? language)
        => IsPersian(language) ? "عملیات" : "Operation";

    /// <summary>Short option label, shown inside the selector and in the header pill.</summary>
    public static string Label(ChatOperationChoice choice, string? language)
    {
        var persian = IsPersian(language);

        return choice switch
        {
            ChatOperationChoice.QuestionAnswering => persian ? "پرسش و پاسخ" : "Question & Answer",
            ChatOperationChoice.Summarization => persian ? "خلاصه‌سازی" : "Summarization",
            ChatOperationChoice.DocumentAnalysis => persian ? "تحلیل سند" : "Document Analysis",
            ChatOperationChoice.KeyPointsExtraction => persian ? "استخراج نکات کلیدی" : "Key Points Extraction",
            _ => persian ? "خودکار" : "Auto",
        };
    }

    /// <summary>One-line description, used as the visible hint and the option tooltip.</summary>
    public static string Description(ChatOperationChoice choice, string? language)
    {
        var persian = IsPersian(language);

        return choice switch
        {
            ChatOperationChoice.QuestionAnswering => persian
                ? "پاسخ به پرسش با استفاده از خط لوله بازیابی اسناد"
                : "Answer questions using the existing RAG pipeline",
            ChatOperationChoice.Summarization => persian
                ? "خلاصه‌سازی اسناد انتخاب‌شده"
                : "Summarize selected documents",
            ChatOperationChoice.DocumentAnalysis => persian
                ? "تحلیل محتوا و ساختار اسناد انتخاب‌شده"
                : "Analyze selected documents",
            ChatOperationChoice.KeyPointsExtraction => persian
                ? "استخراج نکات مهم اسناد انتخاب‌شده"
                : "Extract important points from selected documents",
            _ => persian
                ? "سرور عملیات را بر اساس پیام شما تشخیص می‌دهد"
                : "Backend automatically detects the user's intent",
        };
    }

    /// <summary>Advisory shown when a document operation is picked without a selected document.</summary>
    public static string MissingDocumentsHint(string? language) => IsPersian(language)
        ? "برای این عملیات حداقل یک سند انتخاب کنید."
        : "Select at least one document for this operation.";

    /// <summary>Shown when the backend routes the operation but has not implemented it yet (HTTP 501).</summary>
    public static string Unavailable(string? language) => IsPersian(language)
        ? "این عملیات در سرور هنوز فعال نشده است. عملیات دیگری را انتخاب کنید یا از حالت خودکار استفاده کنید."
        : "This operation is not available on the server yet. Pick another operation or use Auto.";

    private static string Normalize(string? language)
        => string.IsNullOrWhiteSpace(language)
            ? Persian
            : language.Trim().Split('-', '_')[0];
}
