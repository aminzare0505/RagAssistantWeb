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
    public const string ListFailed = "The document list could not be loaded.";
    public const string DetailsFailed = "The document details could not be loaded.";
    public const string UploadFailed = "The document could not be uploaded.";
    public const string UpdateFailed = "The document could not be updated.";
    public const string DeleteFailed = "The document could not be deleted.";

    // Outcomes
    public const string UploadSucceeded = "The document was uploaded and is waiting to be processed.";
    public const string UpdateSucceeded = "The document metadata was updated.";
    public const string DeleteSucceeded = "The document was deleted.";

    // Status mapping
    public const string ValidationFailed = "Some of the values are not valid. Review the form and try again.";
    public const string NotFound = "The document no longer exists. It may have been deleted.";
    public const string Conflict = "The document is referenced by chat messages and cannot be deleted.";
    public const string SessionExpired = "Your session has expired. Sign in again to continue.";
    public const string Forbidden = "Your account does not have permission to perform this action.";
    public const string ServerError = "The server could not complete the request. Please try again later.";
    public const string NetworkError = "The server is unreachable. Check your connection and try again.";
    public const string Timeout = "The server took too long to respond. Please try again.";
    public const string Cancelled = "The operation was cancelled.";
    public const string Unexpected = "The operation failed unexpectedly. Please try again.";

    // Upload validation
    public const string FileRequired = "Choose a file to upload.";
    public const string UnsupportedFileType = "Only PDF, Word, Excel, text and CSV files can be uploaded.";
    public const string FileTooLarge = "The selected file is too large to upload from this browser.";
}
