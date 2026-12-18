namespace RagAssistant.Web.Account;

public sealed record AccountResult<T>(
    bool IsSuccess,
    T? Value,
    string? Message,
    IReadOnlyList<string> Errors,
    int? StatusCode)
{
    public static AccountResult<T> Success(T value, string? message = null)
        => new(true, value, message, [], null);

    public static AccountResult<T> Failure(
        string message,
        IReadOnlyList<string>? errors = null,
        int? statusCode = null)
        => new(false, default, message, errors ?? [], statusCode);
}
