using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Builds the <see cref="Conversation"/> list that is posted to the existing
/// <c>api/Chat/ChatStream</c> endpoint from the messages currently on screen.
/// </summary>
/// <remarks>
/// The request body stays the conversation array the endpoint has always accepted. The documents
/// the user selected for the pending turn do not travel here: the contract carries a single
/// optional <c>DocumentId</c> per entry, while selection is now a list. The ids are sent once per
/// turn on the <c>selectedDocumentIds</c> query parameter instead, so every entry is written
/// without an id and a general-chat request can never repeat a previous selection.
/// </remarks>
public static class ChatRequestHistory
{
    /// <summary>Returns the persisted conversation so far plus the new user message.</summary>
    public static List<Conversation> Build(
        IEnumerable<ChatMessageView> messages,
        string newUserMessage)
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
