namespace RagAssistant.Web.Authentication;

/// <summary>
/// Authentication use cases for the Blazor UI. Business logic lives here, never in Razor components.
/// </summary>
public interface IAuthenticationService
{
    /// <summary><c>true</c> while a token set is held for the current circuit.</summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Signs the user in and stores the issued tokens. The generated API client is used, so the
    /// request/response contract is never duplicated.
    /// </summary>
    Task<LoginResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes the refresh token on the server (best effort) and always clears the local session.
    /// </summary>
    Task LogoutAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the current user projected from the access-token claims, or <c>null</c> when the
    /// user is anonymous.
    /// </summary>
    Task<AuthenticationUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Renews the token pair. Returns <c>false</c> when the session could not be renewed (in which
    /// case the tokens have been cleared).
    /// </summary>
    Task<bool> RefreshTokenAsync(CancellationToken cancellationToken = default);
}
