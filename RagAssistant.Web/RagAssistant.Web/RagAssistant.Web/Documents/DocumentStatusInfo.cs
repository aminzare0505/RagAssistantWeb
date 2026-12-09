using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Presentation projection of the numeric <see cref="FileStatus"/> contract values.
/// </summary>
public sealed record DocumentStatusInfo(string Label, string BadgeClass, string Description, bool IsBusy)
{
    public static DocumentStatusInfo From(FileStatus status) => (int)status switch
    {
        1 => new("Uploaded", "text-bg-info", "Stored and waiting to be processed.", false),
        2 => new("Indexed", "text-bg-success", "Indexed and available to search.", false),
        3 => new("Failed", "text-bg-danger", "Processing failed and the document needs attention.", false),
        4 => new("Processing", "text-bg-warning", "Being processed and indexed.", true),
        5 => new("Processed", "text-bg-success", "Processed successfully.", false),
        6 => new("Deleting", "text-bg-secondary", "Queued for removal.", true),
        _ => new("Unknown", "text-bg-secondary", "The status is not recognised.", false),
    };
}
