using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Chat;

/// <summary>
/// Outcome of a chat use case, mirroring the documents result pattern: user-facing message,
/// backend validation errors, HTTP status and optional structured quota detail, so the UI never
/// inspects exceptions.
/// </summary>
public sealed class ChatResult<T>
{
    private ChatResult(
        bool isSuccess,
        T? value,
        string? message,
        IReadOnlyList<string> errors,
        int? statusCode,
        QuotaExceededDetail? quota)
    {
        IsSuccess = isSuccess;
        Value = value;
        Message = message;
        Errors = errors;
        StatusCode = statusCode;
        Quota = quota;
    }

    public bool IsSuccess { get; }

    public T? Value { get; }

    public string? Message { get; }

    public IReadOnlyList<string> Errors { get; }

    public int? StatusCode { get; }

    public QuotaExceededDetail? Quota { get; }

    public static ChatResult<T> Success(T value) => new(true, value, null, [], null, null);

    public static ChatResult<T> Failure(
        string message,
        IReadOnlyList<string>? errors = null,
        int? statusCode = null,
        QuotaExceededDetail? quota = null)
        => new(false, default, message, errors ?? [], statusCode, quota);
}
