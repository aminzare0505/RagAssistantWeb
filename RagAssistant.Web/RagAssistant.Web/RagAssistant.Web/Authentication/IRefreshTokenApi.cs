namespace RagAssistant.Web.Authentication;

/// <summary>
/// Issues refresh-token calls against the RagAssistant API.
/// </summary>
/// <remarks>
/// Kept separate from the generated <c>IClient</c> on purpose: the generated client runs through
/// the bearer-token handler, which itself depends on the token store. Calling the refresh endpoint
/// through <c>IClient</c> would therefore create a circular dependency
/// (<c>IClient → handler → store → IClient</c>).
/// </remarks>
public interface IRefreshTokenApi
{
    /// <summary>
    /// Exchanges the supplied refresh token for a new token pair, or returns <c>null</c> when the
    /// API rejects the token or cannot be reached.
    /// </summary>
    Task<TokenSet?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
}
