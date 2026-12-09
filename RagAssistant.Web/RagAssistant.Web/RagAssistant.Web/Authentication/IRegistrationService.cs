namespace RagAssistant.Web.Authentication;

/// <summary>
/// Account-registration use case for the Blazor UI. The generated API client owns the HTTP
/// contract, so nothing is duplicated on the web side.
/// </summary>
public interface IRegistrationService
{
    /// <summary>
    /// Creates a new account through the existing registration endpoint. Sign-in is a separate
    /// step: the registration endpoint returns a user, not tokens.
    /// </summary>
    Task<RegistrationResult> RegisterAsync(
        string userName,
        string email,
        string password,
        CancellationToken cancellationToken = default);
}
