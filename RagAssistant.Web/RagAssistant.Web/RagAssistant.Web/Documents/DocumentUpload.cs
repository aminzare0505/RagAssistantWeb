using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Metadata and content of a document upload. The <see cref="Content"/> stream is owned by the
/// caller and must stay open for the duration of the call.
/// </summary>
public sealed record DocumentUpload(
    FileType Type,
    string FileName,
    string? CollectionName,
    long SizeInBytes,
    DocumentVisibility Visibility,
    Stream Content,
    string? ContentType = null);
