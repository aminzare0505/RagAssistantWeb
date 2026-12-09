namespace RagAssistant.Web.Chat;

/// <summary>
/// A chat failure already translated into a user-facing message.
/// </summary>
public sealed class ChatServiceException : Exception
{
    public ChatServiceException(string message, int? statusCode = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    public int? StatusCode { get; }
}
