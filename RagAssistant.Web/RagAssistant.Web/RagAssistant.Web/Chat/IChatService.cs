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
    /// Streams the assistant answer chunk by chunk using the existing <c>api/Chat/ChatStream</c>
    /// contract. The selected document ids and the explicit operation are forwarded as the query
    /// parameters that endpoint already accepts; an empty selection or a <c>null</c> operation
    /// leaves the request identical to the previous general-chat request.
    /// Throws <see cref="ChatServiceException"/> for API/transport failures and
    /// <see cref="OperationCanceledException"/> when the caller cancels.
    /// </summary>
    IAsyncEnumerable<string> StreamAnswerAsync(
        IReadOnlyList<Conversation> history,
        long? conversationId,
        string? title,
        IReadOnlyList<int>? selectedDocumentIds = null,
        ChatOperation? operation = null,
        CancellationToken cancellationToken = default);
}
