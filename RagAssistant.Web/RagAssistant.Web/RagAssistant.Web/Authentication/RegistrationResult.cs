namespace RagAssistant.Web.Authentication;

/// <summary>
/// Result of a registration attempt. Failures always carry a message that is safe to display.
/// </summary>
public sealed record RegistrationResult
{
    public bool Succeeded { get; private init; }

    /// <summary>User-facing reason of the failure; <c>null</c> on success.</summary>
    public string? ErrorMessage { get; private init; }

    public static RegistrationResult Success()
        => new() { Succeeded = true };

    public static RegistrationResult Failure(string message)
        => new() { Succeeded = false, ErrorMessage = message };
}
