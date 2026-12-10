namespace RagAssistant.Web.Documents;

/// <summary>
/// User-facing strings for the documents page.
/// </summary>
/// <remarks>
/// The application has no localization infrastructure yet; like <c>AuthenticationMessages</c> this
/// type is the single place where these strings live so they can move behind an
/// <c>IStringLocalizer</c> later without touching the components.
/// </remarks>
public static class DocumentMessages
{
    // Operations
    public const string ListFailed = "فهرست اسناد بارگذاری نشد.";
    public const string DetailsFailed = "جزئیات سند بارگذاری نشد.";
    public const string UploadFailed = "بارگذاری سند انجام نشد.";
    public const string UpdateFailed = "به‌روزرسانی سند انجام نشد.";
    public const string DeleteFailed = "حذف سند انجام نشد.";

    // Outcomes
    public const string UploadSucceeded = "سند بارگذاری شد و در انتظار پردازش است.";
    public const string UpdateSucceeded = "اطلاعات سند به‌روزرسانی شد.";
    public const string DeleteSucceeded = "سند حذف شد.";

    // Status mapping
    public const string ValidationFailed = "برخی مقادیر معتبر نیستند. فرم را بررسی و دوباره تلاش کنید.";
    public const string NotFound = "این سند دیگر وجود ندارد؛ احتمالاً حذف شده است.";
    public const string Conflict = "این سند در پیام‌های گفتگو استفاده شده و قابل حذف نیست.";
    public const string SessionExpired = "نشست شما منقضی شده است. برای ادامه دوباره وارد شوید.";
    public const string Forbidden = "حساب کاربری شما اجازه انجام این کار را ندارد.";
    public const string ServerError = "سرور نتوانست درخواست را کامل کند. لطفاً بعداً تلاش کنید.";
    public const string NetworkError = "سرور در دسترس نیست. اتصال خود را بررسی و دوباره تلاش کنید.";
    public const string Timeout = "پاسخ سرور بیش از حد طول کشید. لطفاً دوباره تلاش کنید.";
    public const string Cancelled = "عملیات لغو شد.";
    public const string Unexpected = "عملیات به‌طور غیرمنتظره‌ای ناموفق شد. دوباره تلاش کنید.";

    // Upload validation
    public const string FileRequired = "برای بارگذاری یک فایل انتخاب کنید.";
    public const string UnsupportedFileType = "فقط فایل‌های PDF، Word، Excel، متنی و CSV قابل بارگذاری هستند.";
    public const string FileTooLarge = "فایل انتخاب‌شده برای بارگذاری از این مرورگر بیش از حد بزرگ است.";
}
