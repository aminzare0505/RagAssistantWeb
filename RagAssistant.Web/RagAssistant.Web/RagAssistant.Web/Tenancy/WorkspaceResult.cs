namespace RagAssistant.Web.Tenancy;

public sealed record WorkspaceResult(bool Succeeded, string? ErrorMessage)
{
    public static WorkspaceResult Success() => new(true, null);

    public static WorkspaceResult Failure(string message) => new(false, message);
}
