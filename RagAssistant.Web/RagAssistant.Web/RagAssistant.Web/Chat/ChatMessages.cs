namespace RagAssistant.Web.Chat;

/// <summary>
/// User-facing strings for the chat page. Like <c>AuthenticationMessages</c> and
/// <c>DocumentMessages</c>, this is the single place where the strings live so they can move behind
/// an <c>IStringLocalizer</c> later. The chat surface follows the landing page (Persian, RTL).
/// </summary>
public static class ChatMessages
{
    public const string ListFailed = "گفتگوهای شما بارگذاری نشدند.";
    public const string DetailsFailed = "بارگذاری گفتگو انجام نشد.";
    public const string StreamFailed = "پاسخ دستیار کامل نشد.";
    public const string EmptyResponse = "دستیار پاسخ خالی برگرداند.";
    public const string ConversationNotResolved =
        "پاسخ تولید شد، اما گفتگوی جدید هنوز در تاریخچه شما پیدا نشد. برای ادامه یک گفتگوی جدید شروع کنید.";

    public const string ValidationFailed = "درخواست پذیرفته نشد. متن پیام را بررسی کنید و دوباره تلاش کنید.";
    public const string NotFound = "این گفتگو دیگر وجود ندارد.";
    public const string SessionExpired = "نشست شما منقضی شده است. برای ادامه دوباره وارد شوید.";
    public const string Forbidden = "حساب کاربری شما اجازه استفاده از گفتگو را ندارد.";
    public const string ServerError = "سرور نتوانست درخواست را کامل کند. لطفاً کمی بعد دوباره تلاش کنید.";
    public const string OperationUnavailable =
        "این عملیات در سرور هنوز فعال نشده است. عملیات دیگری را انتخاب کنید یا از حالت خودکار استفاده کنید.";
    public const string NetworkError = "سرور در دسترس نیست. اتصال خود را بررسی کنید و دوباره تلاش کنید.";
    public const string Timeout = "پاسخ سرور بیش از حد طول کشید. لطفاً دوباره تلاش کنید.";
    public const string Unexpected = "درخواست به‌طور غیرمنتظره‌ای شکست خورد. لطفاً دوباره تلاش کنید.";

    public const string Stopped = "متوقف شد";
    public const string NotSaved = "در تاریخچه ذخیره نشد";
    public const string NewConversation = "گفتگوی جدید";
    public const string UntitledConversation = "گفتگوی بدون عنوان";

    /// <summary>Title sent to the backend for a new conversation, derived from the first message.</summary>
    public static string TitleFromMessage(string message)
    {
        var normalized = string.Join(' ', message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        if (normalized.Length <= 80)
        {
            return normalized;
        }

        return normalized[..79].TrimEnd() + "…";
    }
}
