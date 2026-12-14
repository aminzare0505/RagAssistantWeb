using RagAssistant.Client.Generated;

namespace RagAssistant.Client.Streaming;

/// <summary>
/// Genuine incremental access to <c>POST api/Chat/ChatStream</c>.
/// </summary>
/// <remarks>
/// The generated <c>IClient.ChatStreamAsync</c> discards the response body, so it cannot be used for
/// progressive rendering. This client consumes the Server-Sent Events stream line by line and
/// yields each text chunk as soon as it arrives.
/// </remarks>
public interface IChatStreamingClient
{
    /// <summary>
    /// Sends the conversation history and streams the assistant answer.
    /// </summary>
    /// <param name="history">Full history; the last item must be the new user message.</param>
    /// <param name="conversationId">Existing conversation to append to, or <c>null</c> for a new one.</param>
    /// <param name="title">Title used when the backend creates a new conversation.</param>
    /// <param name="selectedDocumentIds">
    /// Documents explicitly selected for this turn. They travel on the existing
    /// <c>selectedDocumentIds</c> query parameter (repeated once per id) and are ignored when empty,
    /// which preserves the general-chat request.
    /// </param>
    /// <param name="operation">
    /// Explicit operation, or <c>null</c> to let the backend detect the intent. It travels on the
    /// existing <c>operation</c> query parameter using the generated enum value.
    /// </param>
    /// <param name="cancellationToken">Cancels the request and stops reading chunks.</param>
    /// <exception cref="ChatStreamingException">
    /// The API rejected the request or emitted an <c>error</c> event.
    /// </exception>
    IAsyncEnumerable<string> StreamTextAsync(
        IReadOnlyList<Conversation> history,
        long? conversationId,
        string? title,
        IReadOnlyList<int>? selectedDocumentIds = null,
        ChatOperation? operation = null,
        CancellationToken cancellationToken = default);
}
