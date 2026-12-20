namespace RagAssistant.Web.Demo;

public sealed record DemoResult<T>(
    bool IsSuccess,
    T? Value,
    string? Message,
    IReadOnlyList<string> Errors,
    int? StatusCode)
{
    public static DemoResult<T> Success(T value, string? message = null)
        => new(true, value, message, [], null);

    public static DemoResult<T> Failure(
        string message,
        IReadOnlyList<string>? errors = null,
        int? statusCode = null)
        => new(false, default, message, errors ?? [], statusCode);
}
