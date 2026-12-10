using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Builds the <see cref="Conversation"/> list that is posted to the existing
/// <c>api/Chat/ChatStream</c> endpoint from the messages currently on screen.
/// </summary>
/// <remarks>
/// The contract carries one optional <c>DocumentId</c> per conversation entry and there is no list
/// of document ids, so the document chosen for the pending question is attached to that entry only.
/// When no document is selected every entry is sent without an id, which is the general-chat
/// request: previously selected ids can never leak into it.
/// </remarks>
public static class ChatRequestHistory
{
    /// <summary>
    /// Returns the persisted conversation so far plus the new user message. <paramref name="documentId"/>
    /// is attached to the new user message and to nothing else.
    /// </summary>
    public static List<Conversation> Build(
        IEnumerable<ChatMessageView> messages,
        string newUserMessage,
        int? documentId = null)
    {
        ArgumentNullException.ThrowIfNull(messages);

        var history = new List<Conversation>();

        foreach (var message in messages)
        {
            if (!IsSendable(message))
            {
                continue;
            }

            history.Add(new Conversation
            {
                MessageType = message.Role,
                Text = message.Content,
            });
        }

        history.Add(new Conversation
        {
            MessageType = (MessageEnum)ChatRole.User,
            Text = newUserMessage,
            DocumentId = documentId is > 0 ? documentId : null,
        });

        return history;
    }

    /// <summary>
    /// Messages that belong in the request: persisted server messages with text, never the message
    /// that is still streaming or one that failed to persist.
    /// </summary>
    public static bool IsSendable(ChatMessageView message)
        => message.IsPersisted
           && !message.IsStreaming
           && (message.IsUser || message.IsAssistant)
           && !string.IsNullOrWhiteSpace(message.Content);
}
