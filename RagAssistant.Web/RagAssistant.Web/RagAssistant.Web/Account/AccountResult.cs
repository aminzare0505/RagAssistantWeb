namespace RagAssistant.Web.Account;

public sealed record AccountResult<T>(
    bool IsSuccess,
    T? Value,
    string? Message,
    IReadOnlyList<string> Errors,
    int? StatusCode,
    RagAssistant.Client.Generated.QuotaExceededDetail? Quota = null)
{
    public static AccountResult<T> Success(T value, string? message = null)
        => new(true, value, message, [], null, null);

    public static AccountResult<T> Failure(
        string message,
        IReadOnlyList<string>? errors = null,
        int? statusCode = null,
        RagAssistant.Client.Generated.QuotaExceededDetail? quota = null)
        => new(false, default, message, errors ?? [], statusCode, quota);
}
