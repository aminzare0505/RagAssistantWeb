using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Presentation projection of the numeric <see cref="FileType"/> contract values.
/// </summary>
/// <remarks>
/// NSwag generated numeric members (<c>_0</c>..<c>_5</c>) because the backend enum uses Persian
/// identifiers, therefore the mapping is done by value.
/// </remarks>
public sealed record DocumentTypeInfo(string Label, string ShortLabel, string CssClass)
{
    public const string AcceptAttribute = ".pdf,.doc,.docx,.xls,.xlsx,.txt,.csv";

    public static DocumentTypeInfo From(FileType type) => (int)type switch
    {
        1 => new("PDF", "PDF", "doc-type-pdf"),
        2 => new("Word", "DOC", "doc-type-doc"),
        3 => new("Excel", "XLS", "doc-type-xls"),
        4 => new("Text", "TXT", "doc-type-txt"),
        5 => new("CSV", "CSV", "doc-type-csv"),
        _ => new("Unknown", "?", "doc-type-unknown"),
    };

    /// <summary>
    /// Maps a file name onto the contract type using the extensions the backend accepts. Returns
    /// the zero value (<c>Unknown</c>) when the extension is not supported.
    /// </summary>
    public static FileType TypeFromFileName(string? fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();

        return extension switch
        {
            ".pdf" => (FileType)1,
            ".doc" or ".docx" => (FileType)2,
            ".xls" or ".xlsx" => (FileType)3,
            ".txt" => (FileType)4,
            ".csv" => (FileType)5,
            _ => (FileType)0,
        };
    }
}
