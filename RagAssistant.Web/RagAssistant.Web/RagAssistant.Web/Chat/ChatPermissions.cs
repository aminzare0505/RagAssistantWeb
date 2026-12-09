namespace RagAssistant.Web.Chat;

/// <summary>
/// Chat permission strings emitted by the RagAssistant API. UI gating only; the API enforces them.
/// </summary>
public static class ChatPermissions
{
    public const string Read = "chat.read";
    public const string Create = "chat.create";
}
