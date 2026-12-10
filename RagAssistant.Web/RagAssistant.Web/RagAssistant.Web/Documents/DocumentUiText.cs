using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Persian presentation of the numeric <see cref="FileType"/> and <see cref="FileStatus"/> contract
/// values used by the documents page.
/// </summary>
/// <remarks>
/// The mapping is by numeric value because NSwag generated unnamed members (<c>_0</c>..<c>_6</c>).
/// Only labels are projected here; the values themselves always come from the API, never from the
/// UI.
/// </remarks>
public static class DocumentUiText
{
    public const int UploadedStatus = 1;
    public const int IndexedStatus = 2;
    public const int FailedStatus = 3;
    public const int ProcessingStatus = 4;
    public const int ProcessedStatus = 5;
    public const int DeletingStatus = 6;

    public static string TypeLabel(FileType type) => (int)type switch
    {
        1 => "PDF",
        2 => "Word",
        3 => "Excel",
        4 => "متن",
        5 => "CSV",
        _ => "نامشخص",
    };

    public static string StatusLabel(FileStatus status) => (int)status switch
    {
        UploadedStatus => "بارگذاری‌شده",
        IndexedStatus => "ایندکس‌شده",
        FailedStatus => "ناموفق",
        ProcessingStatus => "در حال پردازش",
        ProcessedStatus => "پردازش‌شده",
        DeletingStatus => "در حال حذف",
        _ => "نامشخص",
    };

    public static string StatusDescription(FileStatus status) => (int)status switch
    {
        UploadedStatus => "ذخیره شده و در انتظار پردازش است.",
        IndexedStatus => "ایندکس شده و برای جست‌وجو در دسترس است.",
        FailedStatus => "پردازش ناموفق بود و سند نیاز به بررسی دارد.",
        ProcessingStatus => "در حال پردازش و ایندکس شدن است.",
        ProcessedStatus => "با موفقیت پردازش شده است.",
        DeletingStatus => "برای حذف در صف قرار گرفته است.",
        _ => "وضعیت این سند مشخص نیست.",
    };

    /// <summary>CSS modifier class for the status pill; the colour is defined in the page styles.</summary>
    public static string StatusCssClass(FileStatus status) => (int)status switch
    {
        UploadedStatus => "is-uploaded",
        IndexedStatus or ProcessedStatus => "is-ready",
        FailedStatus => "is-failed",
        ProcessingStatus or DeletingStatus => "is-busy",
        _ => "is-unknown",
    };
}
