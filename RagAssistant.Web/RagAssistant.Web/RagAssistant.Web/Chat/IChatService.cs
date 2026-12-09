using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Chat use cases for the Blazor UI. Normal operations use the generated client; the answer uses
/// the genuine SSE streaming client.
/// </summary>
public interface IChatService
{
    Task<ChatResult<ChatConversationDtoPagedResult>> GetConversationsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<ChatResult<ChatDetailsDto>> GetConversationAsync(
        long conversationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Streams the assistant answer chunk by chunk. Throws <see cref="ChatServiceException"/> for
    /// API/transport failures and <see cref="OperationCanceledException"/> when the caller cancels.
    /// </summary>
    IAsyncEnumerable<string> StreamAnswerAsync(
        IReadOnlyList<Conversation> history,
        long? conversationId,
        string? title,
        CancellationToken cancellationToken = default);
}
