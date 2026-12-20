using System.Net;
using Microsoft.Extensions.Logging;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Account;
using RagAssistant.Web.Localization;
using RagAssistant.Web.Tenancy;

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
    private readonly IDocumentUploadApi _uploadApi;
    private readonly IDocumentCatalogNotifier _catalogNotifier;
    private readonly ILogger<DocumentService> _logger;
    private readonly LocalizationService _loc;

    public DocumentService(
        IClient client,
        IDocumentUploadApi uploadApi,
        IDocumentCatalogNotifier catalogNotifier,
        ILogger<DocumentService> logger,
        LocalizationService loc)
    {
        _client = client;
        _uploadApi = uploadApi;
        _catalogNotifier = catalogNotifier;
        _logger = logger;
        _loc = loc;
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
                var response = await _client.DocumentsGETAsync(search, page, pageSize, cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<DocumentDtoPagedResult>(
                        response?.IsSuccess == false ? response.Message : null,
                        response?.Errors,
                        response?.StatusCode,
                        _loc["Doc.Msg.ListFailed"],
                        response?.Quota);
                }

                return DocumentResult<DocumentDtoPagedResult>.Success(response.Value);
            },
            _loc["Doc.Msg.ListFailed"],
            cancellationToken);
    }

    public Task<DocumentResult<DocumentDto>> GetDocumentAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.GetByIdAsync(id, cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<DocumentDto>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        _loc["Doc.Msg.DetailsFailed"],
                        response?.Quota);
                }

                return DocumentResult<DocumentDto>.Success(response.Value);
            },
            _loc["Doc.Msg.DetailsFailed"],
            cancellationToken);
    }

    public Task<DocumentResult<DocumentUploadReceipt>> UploadAsync(
        DocumentUpload upload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upload);

        if (!DocumentVisibilityInfo.IsValid((int)upload.Visibility))
        {
            return Task.FromResult(DocumentResult<DocumentUploadReceipt>.Failure(
                _loc["Doc.Validation.VisibilityInvalid"]));
        }

        return SendAsync(
            async token =>
            {
                var apiResult = await _uploadApi.UploadAsync(upload, token);

                switch (apiResult.Outcome)
                {
                    case DocumentUploadOutcome.Success when apiResult.DocumentId is > 0:
                        _catalogNotifier.NotifyChanged();
                        return DocumentResult<DocumentUploadReceipt>.Success(
                            new DocumentUploadReceipt(apiResult.DocumentId.Value, apiResult.Message));

                    case DocumentUploadOutcome.ApplicationFailure:
                        return DocumentResult<DocumentUploadReceipt>.Failure(
                            FirstMessage(apiResult.Message, _loc["Doc.Msg.UploadFailed"]),
                            apiResult.Errors,
                            apiResult.StatusCode,
                            apiResult.Quota);

                    case DocumentUploadOutcome.HttpFailure:
                        return MapHttpFailure<DocumentUploadReceipt>(
                            apiResult.StatusCode ?? 0,
                            apiResult.Message,
                            apiResult.Errors,
                            _loc["Doc.Msg.UploadFailed"],
                            apiResult.Quota);

                    default:
                        return DocumentResult<DocumentUploadReceipt>.Failure(
                            FirstMessage(apiResult.Message, _loc["Doc.Msg.Unexpected"]),
                            apiResult.Errors,
                            apiResult.StatusCode);
                }
            },
            _loc["Doc.Msg.UploadFailed"],
            cancellationToken);
    }

    public Task<DocumentResult<DocumentDto>> UpdateMetadataAsync(
        int id,
        FileType type,
        string fileName,
        string? collectionName,
        long? sizeInBytes,
        DocumentVisibility visibility,
        CancellationToken cancellationToken = default)
    {
        if (!DocumentVisibilityInfo.IsValid((int)visibility))
        {
            return Task.FromResult(DocumentResult<DocumentDto>.Failure(
                _loc["Doc.Validation.VisibilityInvalid"]));
        }

        return SendAsync(
            async token =>
            {
                var request = new UpdateDocumentRequest
                {
                    Type = type,
                    FileName = fileName,
                    CollectionName = string.IsNullOrWhiteSpace(collectionName) ? null : collectionName.Trim(),
                    SizeInBytes = sizeInBytes,
                    Visibility = DocumentVisibilityInfo.Effective(visibility),
                };

                var response = await _client.DocumentsPUTAsync(id, body: request, cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<DocumentDto>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        _loc["Doc.Msg.UpdateFailed"],
                        response?.Quota);
                }

                _catalogNotifier.NotifyChanged();
                return DocumentResult<DocumentDto>.Success(response.Value);
            },
            _loc["Doc.Msg.UpdateFailed"],
            cancellationToken);
    }

    public Task<DocumentResult<bool>> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.DocumentsDELETEAsync(id, cancellationToken: token);

                if (response is null || !response.IsSuccess)
                {
                    return EnvelopeFailure<bool>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        _loc["Doc.Msg.DeleteFailed"],
                        response?.Quota);
                }

                _catalogNotifier.NotifyChanged();
                return DocumentResult<bool>.Success(response.Value, response.Message);
            },
            _loc["Doc.Msg.DeleteFailed"],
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
            return DocumentResult<T>.Failure(_loc["Doc.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            // HttpClient timeout (the caller did not cancel).
            _logger.LogWarning("A documents request timed out.");
            return DocumentResult<T>.Failure(_loc["Doc.Msg.Timeout"]);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(
                "A documents request failed at the transport level: {Error}.",
                ex.HttpRequestError);
            return DocumentResult<T>.Failure(_loc["Doc.Msg.NetworkError"]);
        }
        catch (TenantContextRequiredException)
        {
            return DocumentResult<T>.Failure(_loc["Workspace.Msg.SelectionRequired"]);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "A documents request failed unexpectedly.");
            return DocumentResult<T>.Failure(_loc["Doc.Msg.Unexpected"]);
        }
    }

    private DocumentResult<T> ApiFailure<T>(ApiException exception, string fallbackMessage)
    {
        var (message, errors) = ExtractEnvelope(exception);
        var quota = QuotaExceededParser.FromApiException(exception);

        return MapHttpFailure<T>(exception.StatusCode, message, errors, fallbackMessage, quota);
    }

    private DocumentResult<T> MapHttpFailure<T>(
        int statusCode,
        string? message,
        IReadOnlyList<string>? errors,
        string fallbackMessage,
        QuotaExceededDetail? quota = null)
    {
        var errorList = errors ?? [];

        return statusCode switch
        {
            (int)HttpStatusCode.BadRequest => DocumentResult<T>.Failure(
                FirstMessage(message, _loc["Doc.Msg.ValidationFailed"]),
                errorList,
                statusCode,
                quota),
            (int)HttpStatusCode.Unauthorized => DocumentResult<T>.Failure(
                _loc["Doc.Msg.SessionExpired"],
                null,
                statusCode,
                quota),
            (int)HttpStatusCode.Forbidden => DocumentResult<T>.Failure(
                _loc["Doc.Msg.Forbidden"],
                null,
                statusCode,
                quota),
            (int)HttpStatusCode.NotFound => DocumentResult<T>.Failure(
                FirstMessage(message, _loc["Doc.Msg.NotFound"]),
                null,
                statusCode,
                quota),
            (int)HttpStatusCode.Conflict => DocumentResult<T>.Failure(
                FirstMessage(message, _loc["Doc.Msg.Conflict"]),
                errorList,
                statusCode,
                quota),
            >= 500 => DocumentResult<T>.Failure(
                _loc["Doc.Msg.ServerError"],
                null,
                statusCode,
                quota),
            _ => DocumentResult<T>.Failure(
                FirstMessage(message, fallbackMessage),
                errorList,
                statusCode,
                quota),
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

    private DocumentResult<T> EnvelopeFailure<T>(
        string? message,
        ICollection<string>? errors,
        int? statusCode,
        string fallbackMessage,
        QuotaExceededDetail? quota = null)
        => MapHttpFailure<T>(statusCode ?? 0, message, ToErrors(errors), fallbackMessage, quota);

    private static string FirstMessage(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();
}

