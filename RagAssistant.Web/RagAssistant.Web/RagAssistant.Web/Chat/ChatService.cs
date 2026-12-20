using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using RagAssistant.Client.Generated;
using RagAssistant.Client.Streaming;
using RagAssistant.Web.Account;
using RagAssistant.Web.Localization;
using RagAssistant.Web.Tenancy;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Chat use cases on top of the generated client and the SSE streaming client.
/// </summary>
/// <remarks>
/// Envelopes and exceptions are mapped to <see cref="ChatResult{T}"/> /
/// <see cref="ChatServiceException"/> so no exception detail reaches the UI. Message content is
/// never logged.
/// </remarks>
public sealed class ChatService : IChatService
{
    private readonly IClient _client;
    private readonly IChatStreamingClient _streamingClient;
    private readonly ILogger<ChatService> _logger;
    private readonly LocalizationService _loc;

    public ChatService(
        IClient client,
        IChatStreamingClient streamingClient,
        ILogger<ChatService> logger,
        LocalizationService loc)
    {
        _client = client;
        _streamingClient = streamingClient;
        _logger = logger;
        _loc = loc;
    }

    public Task<ChatResult<ChatConversationDtoPagedResult>> GetConversationsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.GetUserChatsAsync(page, pageSize, cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<ChatConversationDtoPagedResult>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        _loc["Chat.Msg.ListFailed"],
                        response?.Quota);
                }

                return ChatResult<ChatConversationDtoPagedResult>.Success(response.Value);
            },
            _loc["Chat.Msg.ListFailed"],
            cancellationToken);
    }

    public Task<ChatResult<ChatDetailsDto>> GetConversationAsync(
        long conversationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.GetChatDetailsAsync(conversationId, page, pageSize, cancellationToken: token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<ChatDetailsDto>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        _loc["Chat.Msg.DetailsFailed"],
                        response?.Quota);
                }

                return ChatResult<ChatDetailsDto>.Success(response.Value);
            },
            _loc["Chat.Msg.DetailsFailed"],
            cancellationToken);
    }

    public async IAsyncEnumerable<string> StreamAnswerAsync(
        IReadOnlyList<Conversation> history,
        long? conversationId,
        string? title,
        IReadOnlyList<int>? selectedDocumentIds = null,
        ChatOperation? operation = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await using var enumerator = _streamingClient
            .StreamTextAsync(history, conversationId, title, selectedDocumentIds, operation, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        while (true)
        {
            var moved = false;
            Exception? failure = null;

            try
            {
                moved = await enumerator.MoveNextAsync();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            if (failure is not null)
            {
                throw MapStreamFailure(failure);
            }

            if (!moved)
            {
                yield break;
            }

            yield return enumerator.Current;
        }
    }

    private ChatServiceException MapStreamFailure(Exception exception)
    {
        _logger.LogInformation(
            "The chat stream failed: {FailureType}.",
            exception.GetType().Name);

        return exception switch
        {
            TenantContextRequiredException => new ChatServiceException(
                _loc["Workspace.Msg.SelectionRequired"],
                null,
                exception),
            ChatStreamingException streaming => new ChatServiceException(
                MapStatus(streaming.StatusCode, streaming.Message),
                streaming.StatusCode,
                streaming,
                streaming.Quota),
            HttpRequestException transport => new ChatServiceException(
                _loc["Chat.Msg.NetworkError"],
                null,
                transport),
            TaskCanceledException timeout => new ChatServiceException(
                _loc["Chat.Msg.Timeout"],
                null,
                timeout),
            _ => new ChatServiceException(_loc["Chat.Msg.Unexpected"], null, exception),
        };
    }

    private async Task<ChatResult<T>> SendAsync<T>(
        Func<CancellationToken, Task<ChatResult<T>>> call,
        string fallbackMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            return await call(cancellationToken);
        }
        catch (ApiException exception)
        {
            _logger.LogInformation(
                "A chat request failed with HTTP {StatusCode}.",
                exception.StatusCode);

            return ApiFailure<T>(exception, fallbackMessage);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return ChatResult<T>.Failure(_loc["Chat.Msg.Cancelled"]);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("A chat request timed out.");
            return ChatResult<T>.Failure(_loc["Chat.Msg.Timeout"]);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "A chat request failed at the transport level: {Error}.",
                exception.HttpRequestError);
            return ChatResult<T>.Failure(_loc["Chat.Msg.NetworkError"]);
        }
        catch (TenantContextRequiredException)
        {
            return ChatResult<T>.Failure(_loc["Workspace.Msg.SelectionRequired"]);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A chat request failed unexpectedly.");
            return ChatResult<T>.Failure(_loc["Chat.Msg.Unexpected"]);
        }
    }

    private ChatResult<T> ApiFailure<T>(ApiException exception, string fallbackMessage)
    {
        var (message, errors) = ExtractEnvelope(exception);
        var quota = QuotaExceededParser.FromApiException(exception);

        return exception.StatusCode switch
        {
            (int)HttpStatusCode.BadRequest => ChatResult<T>.Failure(
                FirstMessage(message, _loc["Chat.Msg.ValidationFailed"]),
                errors,
                exception.StatusCode,
                quota),
            (int)HttpStatusCode.Unauthorized => ChatResult<T>.Failure(
                _loc["Chat.Msg.SessionExpired"],
                null,
                exception.StatusCode,
                quota),
            (int)HttpStatusCode.Forbidden => ChatResult<T>.Failure(
                _loc["Chat.Msg.Forbidden"],
                null,
                exception.StatusCode,
                quota),
            (int)HttpStatusCode.NotFound => ChatResult<T>.Failure(
                FirstMessage(message, _loc["Chat.Msg.NotFound"]),
                null,
                exception.StatusCode,
                quota),
            >= 500 => ChatResult<T>.Failure(
                _loc["Chat.Msg.ServerError"],
                null,
                exception.StatusCode,
                quota),
            _ => ChatResult<T>.Failure(
                FirstMessage(message, fallbackMessage),
                errors,
                exception.StatusCode,
                quota),
        };
    }

    private static (string? Message, IReadOnlyList<string> Errors) ExtractEnvelope(ApiException exception)
    {
        return exception switch
        {
            ApiException<ChatConversationDtoPagedResultApiResponse> typed =>
                (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            ApiException<ChatDetailsDtoApiResponse> typed =>
                (typed.Result?.Message, ToErrors(typed.Result?.Errors)),
            _ => (null, []),
        };
    }

    private static IReadOnlyList<string> ToErrors(ICollection<string>? errors)
        => errors is null ? [] : errors.Where(error => !string.IsNullOrWhiteSpace(error)).ToArray();

    private ChatResult<T> EnvelopeFailure<T>(
        string? message,
        ICollection<string>? errors,
        int? statusCode,
        string fallbackMessage,
        QuotaExceededDetail? quota = null)
    {
        return ChatResult<T>.Failure(
            MapStatus(statusCode, message, fallbackMessage),
            ToErrors(errors),
            statusCode,
            quota);
    }

    private string MapStatus(int? statusCode, string? message, string? fallbackMessage = null)
    {
        var fallback = fallbackMessage ?? _loc["Chat.Msg.StreamFailed"];

        return statusCode switch
        {
            (int)HttpStatusCode.BadRequest => FirstMessage(message, _loc["Chat.Msg.ValidationFailed"]),
            (int)HttpStatusCode.Unauthorized => _loc["Chat.Msg.SessionExpired"],
            (int)HttpStatusCode.Forbidden => _loc["Chat.Msg.Forbidden"],
            (int)HttpStatusCode.NotFound => FirstMessage(message, _loc["Chat.Msg.NotFound"]),
            (int)HttpStatusCode.NotImplemented => _loc["Chat.Msg.OperationUnavailable"],
            >= 500 => _loc["Chat.Msg.ServerError"],
            null => FirstMessage(message, fallback),
            _ => FirstMessage(message, fallback),
        };
    }

    private static string FirstMessage(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();
}
