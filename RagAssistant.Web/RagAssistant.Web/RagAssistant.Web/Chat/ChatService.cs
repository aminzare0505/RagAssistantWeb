using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using RagAssistant.Client.Generated;
using RagAssistant.Client.Streaming;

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

    public ChatService(
        IClient client,
        IChatStreamingClient streamingClient,
        ILogger<ChatService> logger)
    {
        _client = client;
        _streamingClient = streamingClient;
        _logger = logger;
    }

    public Task<ChatResult<ChatConversationDtoPagedResult>> GetConversationsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            async token =>
            {
                var response = await _client.GetUserChatsAsync(page, pageSize, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<ChatConversationDtoPagedResult>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        ChatMessages.ListFailed);
                }

                return ChatResult<ChatConversationDtoPagedResult>.Success(response.Value);
            },
            ChatMessages.ListFailed,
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
                var response = await _client.GetChatDetailsAsync(conversationId, page, pageSize, token);

                if (response is null || !response.IsSuccess || response.Value is null)
                {
                    return EnvelopeFailure<ChatDetailsDto>(
                        response?.Message,
                        response?.Errors,
                        response?.StatusCode,
                        ChatMessages.DetailsFailed);
                }

                return ChatResult<ChatDetailsDto>.Success(response.Value);
            },
            ChatMessages.DetailsFailed,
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
            ChatStreamingException streaming => new ChatServiceException(
                MapStatus(streaming.StatusCode, streaming.Message),
                streaming.StatusCode,
                streaming),
            HttpRequestException transport => new ChatServiceException(
                ChatMessages.NetworkError,
                null,
                transport),
            TaskCanceledException timeout => new ChatServiceException(
                ChatMessages.Timeout,
                null,
                timeout),
            _ => new ChatServiceException(ChatMessages.Unexpected, null, exception),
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
            return ChatResult<T>.Failure("The request was cancelled.");
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("A chat request timed out.");
            return ChatResult<T>.Failure(ChatMessages.Timeout);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(
                "A chat request failed at the transport level: {Error}.",
                exception.HttpRequestError);
            return ChatResult<T>.Failure(ChatMessages.NetworkError);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A chat request failed unexpectedly.");
            return ChatResult<T>.Failure(ChatMessages.Unexpected);
        }
    }

    private static ChatResult<T> ApiFailure<T>(ApiException exception, string fallbackMessage)
    {
        var (message, errors) = ExtractEnvelope(exception);

        return exception.StatusCode switch
        {
            (int)HttpStatusCode.BadRequest => ChatResult<T>.Failure(
                FirstMessage(message, ChatMessages.ValidationFailed),
                errors,
                exception.StatusCode),
            (int)HttpStatusCode.Unauthorized => ChatResult<T>.Failure(
                ChatMessages.SessionExpired,
                null,
                exception.StatusCode),
            (int)HttpStatusCode.Forbidden => ChatResult<T>.Failure(
                ChatMessages.Forbidden,
                null,
                exception.StatusCode),
            (int)HttpStatusCode.NotFound => ChatResult<T>.Failure(
                FirstMessage(message, ChatMessages.NotFound),
                null,
                exception.StatusCode),
            >= 500 => ChatResult<T>.Failure(
                ChatMessages.ServerError,
                null,
                exception.StatusCode),
            _ => ChatResult<T>.Failure(
                FirstMessage(message, fallbackMessage),
                errors,
                exception.StatusCode),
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

    private static ChatResult<T> EnvelopeFailure<T>(
        string? message,
        ICollection<string>? errors,
        int? statusCode,
        string fallbackMessage)
    {
        return ChatResult<T>.Failure(
            MapStatus(statusCode, message, fallbackMessage),
            ToErrors(errors),
            statusCode);
    }

    private static string MapStatus(int? statusCode, string? message, string fallbackMessage = ChatMessages.StreamFailed)
    {
        return statusCode switch
        {
            (int)HttpStatusCode.BadRequest => FirstMessage(message, ChatMessages.ValidationFailed),
            (int)HttpStatusCode.Unauthorized => ChatMessages.SessionExpired,
            (int)HttpStatusCode.Forbidden => ChatMessages.Forbidden,
            (int)HttpStatusCode.NotFound => FirstMessage(message, ChatMessages.NotFound),
            (int)HttpStatusCode.NotImplemented => ChatMessages.OperationUnavailable,
            >= 500 => ChatMessages.ServerError,
            null => FirstMessage(message, fallbackMessage),
            _ => FirstMessage(message, fallbackMessage),
        };
    }

    private static string FirstMessage(string? message, string fallback)
        => string.IsNullOrWhiteSpace(message) ? fallback : message.Trim();
}
