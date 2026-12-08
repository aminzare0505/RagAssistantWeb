namespace RagAssistant.Web.Authentication;

/// <summary>
/// Result of a sign-in attempt. Failures always carry a message that is safe to display.
/// </summary>
public sealed record LoginResult
{
    public bool Succeeded { get; private init; }

    /// <summary>Localized, user-facing reason of the failure; <c>null</c> on success.</summary>
    public string? ErrorMessage { get; private init; }

    /// <summary>The authenticated user; <c>null</c> when the sign-in failed.</summary>
    public AuthenticationUser? User { get; private init; }

    public static LoginResult Success(AuthenticationUser user)
        => new() { Succeeded = true, User = user };

    public static LoginResult Failure(string message)
        => new() { Succeeded = false, ErrorMessage = message };
}
