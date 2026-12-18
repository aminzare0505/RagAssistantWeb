using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Document use cases for the Blazor UI. Implemented on top of the generated API client; no HTTP
/// call, DTO or status code is invented here.
/// </summary>
public interface IDocumentService
{
    /// <summary>Loads one page of documents, optionally filtered by a server-side search term.</summary>
    Task<DocumentResult<DocumentDtoPagedResult>> GetDocumentsAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>Loads the current metadata of a single document.</summary>
    Task<DocumentResult<DocumentDto>> GetDocumentAsync(
        int id,
        CancellationToken cancellationToken = default);

    /// <summary>Uploads a new document (metadata + content) in one multipart request.</summary>
    Task<DocumentResult<DocumentUploadReceipt>> UploadAsync(
        DocumentUpload upload,
        CancellationToken cancellationToken = default);

    /// <summary>Replaces the client-owned metadata of an existing document.</summary>
    Task<DocumentResult<DocumentDto>> UpdateMetadataAsync(
        int id,
        FileType type,
        string fileName,
        string? collectionName,
        long? sizeInBytes,
        DocumentVisibility visibility,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a document and its indexed content.</summary>
    Task<DocumentResult<bool>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
