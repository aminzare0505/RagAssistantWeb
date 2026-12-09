using System.Globalization;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Formatting helpers for document metadata. Kept out of the components so they are testable and
/// consistent across the list and the details dialog.
/// </summary>
public static class DocumentFormat
{
    /// <summary>Human-readable size using binary units; an absent or non-positive size renders as a dash.</summary>
    public static string Size(long? bytes)
    {
        if (bytes is null || bytes.Value <= 0)
        {
            return "—";
        }

        var value = bytes.Value;

        if (value < 1024)
        {
            return $"{value} B";
        }

        if (value < 1024L * 1024)
        {
            return $"{value / 1024d:0.#} KB";
        }

        if (value < 1024L * 1024 * 1024)
        {
            return $"{value / (1024d * 1024):0.#} MB";
        }

        return $"{value / (1024d * 1024 * 1024):0.##} GB";
    }

    /// <summary>Local date/time for display; the API contract is UTC.</summary>
    public static string Created(DateTimeOffset? value)
        => value is null
            ? "—"
            : value.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Full round-trip value for the <c>title</c> attribute.</summary>
    public static string CreatedFull(DateTimeOffset? value)
        => value is null
            ? string.Empty
            : value.Value.ToLocalTime().ToString("O", CultureInfo.InvariantCulture);

    /// <summary>Display name for a document, falling back to its id.</summary>
    public static string DisplayName(string? fileName, int id)
        => string.IsNullOrWhiteSpace(fileName) ? $"Document #{id}" : fileName;
    public static string DisplayName(string? fileName)
        => string.IsNullOrWhiteSpace(fileName) ? $"Document #" : fileName;
}
