using System.Net;
using Microsoft.Extensions.Logging;
using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Documents;

/// <summary>
/// Implementation of the document use cases on top of the generated <see cref="IClient"/>.
/// </summary>
/// <remarks>
/// The HTTP contract belongs to the generated client; this class only maps envelopes and
/// exceptions onto <see cref="DocumentResult{T}"/> so no exception detail reaches the UI. Document
/// names and file content are never logged.
/// </remarks>
public sealed class DocumentService : IDocumentService
{
    private readonly IClient _client;
    private readonly ILogger<DocumentService> _logger;

    public DocumentService(IClient client, ILogger<DocumentService> logger)
    {
        _client = client;
        _logger = logger;
    }

    public Task<DocumentResult<DocumentDtoPagedResult>> GetDocumentsAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.DocumentsGETAsync(search, page, pageSize, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<DocumentDtoPagedResult>(
                        response?.IsSuccess == false ? response.Message : null,
                        response?.Errors,
                        response?.StatusCode,
                        DocumentMessages.ListFailed);
                }

                return DocumentResult<DocumentDtoPagedResult>.Success(response.Value);
            },
            DocumentMessages.ListFailed,
            cancellationToken);
    }

    public Task<DocumentResult<DocumentDto>> GetDocumentAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.GetByIdAsync(id, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<DocumentDto>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        DocumentMessages.DetailsFailed);
                }

                return DocumentResult<DocumentDto>.Success(response.Value);
            },
            DocumentMessages.DetailsFailed,
            cancellationToken);
    }

    public Task<DocumentResult<bool>> UploadAsync(
        DocumentUpload upload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upload);

        return SendAsync(
            async token =>
            {
                var file = new FileParameter(upload.Content, upload.FileName);

              await _client.DocumentsPOSTAsync(
                    upload.Type,
                    upload.FileName,
                    upload.CollectionName ?? string.Empty,
                    upload.SizeInBytes,
                    file,
                    token);
                 

                return DocumentResult<bool>.Success(true);
            },
            DocumentMessages.UploadFailed,
            cancellationToken);
    }

    public Task<DocumentResult<DocumentDto>> UpdateMetadataAsync(
        int id,
        FileType type,
        string fileName,
        string? collectionName,
        long? sizeInBytes,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var request = new UpdateDocumentRequest
                {
                    Type = type,
                    FileName = fileName,
                    CollectionName = string.IsNullOrWhiteSpace(collectionName) ? null : collectionName,
                    SizeInBytes = sizeInBytes,
                };

                var response = await _client.DocumentsPUTAsync(id, request, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<DocumentDto>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        DocumentMessages.UpdateFailed);
                }

                return DocumentResult<DocumentDto>.Success(response.Value);
            },
            DocumentMessages.UpdateFailed,
            cancellationToken);
    }

    public Task<DocumentResult<bool>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.DocumentsDELETEAsync(id, token);

                if (response is null || !response.IsSuccess)
                {
                    return EnvelopeFailure<bool>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        DocumentMessages.DeleteFailed);
                }

                return DocumentResult<bool>.Success(response.Value);
            },
            DocumentMessages.DeleteFailed,
            cancellationToken);
    }

    private async Task<DocumentResult<T>> SendAsync<T>(
        Func<CancellationToken, Task<DocumentResult<T>>> call,
        string fallbackMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            return await call(cancellationToken);
        }
        catch (ApiException ex)
        {
            _logger.LogInformation(
                "A documents request failed with HTTP {StatusCode}.",
                ex.StatusCode);

            return ApiFailure<T>(ex, fallbackMessage);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return DocumentResult<T>.Failure(DocumentMessages.Cancelled);
        }
        catch (TaskCanceledException)
        {
            // HttpClient timeout (the caller did not cancel).
            _logger.LogWarning("A documents request timed out.");
            return DocumentResult<T>.Failure(DocumentMessages.Timeout);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                "A documents request failed at the transport level: {Error}.",
                ex.HttpRequestError);
            return DocumentResult<T>.Failure(DocumentMessages.NetworkError);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "A documents request failed unexpectedly.");
            return DocumentResult<T>.Failure(DocumentMessages.Unexpected);
        }
    }

    private static DocumentResult<T> ApiFailure<T>(ApiException exception, string fallbackMessage)
    {
        var (message, errors) = ExtractEnvelope(exception);

        return exception.StatusCode switch
        {
            (int)HttpStatusCode.BadRequest => DocumentResult<T>.Failure(
                FirstMessage(message, DocumentMessages.ValidationFailed),
                errors,
                exception.StatusCode),
            (int)HttpStatusCode.Unauthorized => DocumentResult<T>.Failure(
                DocumentMessages.SessionExpired,
                null,
                exception.StatusCode),
            (int)HttpStatusCode.Forbidden => DocumentResult<T>.Failure(
                DocumentMessages.Forbidden,
                null,
                exception.StatusCode),
            (int)HttpStatusCode.NotFound => DocumentResult<T>.Failure(
                FirstMessage(message, DocumentMessages.NotFound),
                null,
                exception.StatusCode),
            (int)HttpStatusCode.Conflict => DocumentResult<T>.Failure(
                FirstMessage(message, DocumentMessages.Conflict),
                null,
                exception.StatusCode),
            >= 500 => DocumentResult<T>.Failure(
                DocumentMessages.ServerError,
                null,
                exception.StatusCode),
            _ => DocumentResult<T>.Failure(
                FirstMessage(message, fallbackMessage),
                errors,
                exception.StatusCode),
        };
    }

    private static (string? Message, IReadOnlyList<string> Errors) ExtractEnvelope(ApiException exception)
    {
        return exception switch
        {
            ApiException<DocumentDtoApiResponse> typed =>
                (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            ApiException<DocumentDtoPagedResultApiResponse> typed =>
                (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            ApiException<BooleanApiResponse> typed =>
                (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            _ => (null, []),
        };
    }

    private static IReadOnlyList<string> ToErrors(ICollection<string>? errors)
        => errors is null ? [] : errors.Where(error => !string.IsNullOrWhiteSpace(error)).ToArray();

    private static DocumentResult<T> EnvelopeFailure<T>(
        string? message,
        ICollection<string>? errors,
        int? statusCode,
        string fallbackMessage)
    {
        var mappedStatusCode = statusCode ?? 0;

        var mappedMessage = mappedStatusCode switch
        {
            (int)HttpStatusCode.Unauthorized => DocumentMessages.SessionExpired,
            (int)HttpStatusCode.Forbidden => DocumentMessages.Forbidden,
            (int)HttpStatusCode.NotFound => FirstMessage(message, DocumentMessages.NotFound),
            (int)HttpStatusCode.Conflict => FirstMessage(message, DocumentMessages.Conflict),
            >= 500 => DocumentMessages.ServerError,
            _ => FirstMessage(message, fallbackMessage),
        };

        return DocumentResult<T>.Failure(mappedMessage, ToErrors(errors), statusCode);
    }

    private static string FirstMessage(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();
}
