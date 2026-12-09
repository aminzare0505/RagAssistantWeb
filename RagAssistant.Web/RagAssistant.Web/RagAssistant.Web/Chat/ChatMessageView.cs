using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Chat;

/// <summary>
/// UI state of one message. Persisted messages come from <c>GetChatDetails</c>; streamed messages
/// exist only in the circuit until the conversation details are reloaded.
/// </summary>
public sealed class ChatMessageView
{
    public long? Id { get; init; }

    public MessageEnum Role { get; init; }

    public string Content { get; set; } = string.Empty;

    public DateTimeOffset? CreatedAt { get; init; }

    public IReadOnlyList<ChatMessageSourceDto> Sources { get; init; } = [];

    /// <summary>True while chunks are being appended.</summary>
    public bool IsStreaming { get; set; }

    /// <summary>False for a stopped or unresolved answer that the backend did not persist.</summary>
    public bool IsPersisted { get; set; } = true;

    public bool WasStopped { get; set; }

    public bool IsUser => (int)Role == ChatRole.User;

    public bool IsAssistant => (int)Role == ChatRole.Assistant;

    public static ChatMessageView FromDetails(ChatMessageDetailsDto details) => new()
    {
        Id = details.Message.Id,
        Role = details.Message.Role,
        Content = details.Message.Content ?? string.Empty,
        CreatedAt = details.Message.CreatedAt,
        Sources = details.Sources?.ToArray() ?? [],
    };
}
