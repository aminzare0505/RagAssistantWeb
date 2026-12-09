namespace RagAssistant.Web.Documents;

/// <summary>
/// Browser-side transport guard for uploads.
/// </summary>
/// <remarks>
/// The API contract defines no maximum document size, so this value is <b>not</b> a server rule: it
/// only bounds how much data the Blazor circuit will stream from the browser in one upload. The
/// server enforces its own request limits and rejects oversized payloads.
/// </remarks>
public static class DocumentUploadLimits
{
    public const long MaxBytes = 100L * 1024 * 1024;
}
