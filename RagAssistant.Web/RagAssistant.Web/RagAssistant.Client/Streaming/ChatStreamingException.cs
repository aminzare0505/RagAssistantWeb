namespace RagAssistant.Client.Streaming;

/// <summary>
/// Raised when a chat streaming request fails before or during the stream. The message is safe to
/// surface: it is either the API envelope message or a generic description, never an internal
/// exception detail.
/// </summary>
public sealed class ChatStreamingException : Exception
{
    public ChatStreamingException(string message, int? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    /// <summary>HTTP status code when the failure came from the response; <c>null</c> for stream errors.</summary>
    public int? StatusCode { get; }
}
