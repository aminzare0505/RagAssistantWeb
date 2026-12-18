namespace RagAssistant.Web.Documents;

/// <summary>
/// Outcome of a document use case. Carries a user-facing message, the backend validation errors
/// and the HTTP status code (when one was received) so the UI never has to inspect exceptions.
/// </summary>
public sealed class DocumentResult<T>
{
    private DocumentResult(
        bool isSuccess,
        T? value,
        string? message,
        IReadOnlyList<string> errors,
        int? statusCode)
    {
        IsSuccess = isSuccess;
        Value = value;
        Message = message;
        Errors = errors;
        StatusCode = statusCode;
    }

    public bool IsSuccess { get; }

    public T? Value { get; }

    public string? Message { get; }

    public IReadOnlyList<string> Errors { get; }

    public int? StatusCode { get; }

    public static DocumentResult<T> Success(T value, string? message = null)
        => new(true, value, message, [], null);

    public static DocumentResult<T> Failure(
        string message,
        IReadOnlyList<string>? errors = null,
        int? statusCode = null)
        => new(false, default, message, errors ?? [], statusCode);
}
