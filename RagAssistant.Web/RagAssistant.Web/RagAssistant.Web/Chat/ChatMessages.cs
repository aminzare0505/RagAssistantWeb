namespace RagAssistant.Web.Chat;

/// <summary>
/// User-facing strings for the chat page. Like <c>AuthenticationMessages</c> and
/// <c>DocumentMessages</c>, this is the single place where the strings live so they can move behind
/// an <c>IStringLocalizer</c> later.
/// </summary>
public static class ChatMessages
{
    public const string ListFailed = "Your conversations could not be loaded.";
    public const string DetailsFailed = "The conversation could not be loaded.";
    public const string StreamFailed = "The assistant response could not be completed.";
    public const string EmptyResponse = "The assistant returned an empty response.";
    public const string ConversationNotResolved =
        "The answer was generated, but the new conversation could not be found in your history yet. Start a new chat to continue.";

    public const string ValidationFailed = "The request was rejected. Review the message and try again.";
    public const string NotFound = "The conversation no longer exists.";
    public const string SessionExpired = "Your session has expired. Sign in again to continue.";
    public const string Forbidden = "Your account does not have permission to use chat.";
    public const string ServerError = "The server could not complete the request. Please try again later.";
    public const string NetworkError = "The server is unreachable. Check your connection and try again.";
    public const string Timeout = "The server took too long to respond. Please try again.";
    public const string Unexpected = "The request failed unexpectedly. Please try again.";

    public const string Stopped = "Stopped";
    public const string NotSaved = "Not saved to history";
    public const string NewConversation = "New conversation";
    public const string UntitledConversation = "Untitled conversation";

    /// <summary>Title sent to the backend for a new conversation, derived from the first message.</summary>
    public static string TitleFromMessage(string message)
    {
        var normalized = string.Join(' ', message.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        if (normalized.Length <= 80)
        {
            return normalized;
        }

        return normalized[..79].TrimEnd() + "…";
    }
}
