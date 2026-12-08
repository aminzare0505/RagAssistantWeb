using System.Security.Claims;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Builds a <see cref="ClaimsPrincipal"/> from the claims carried by the access token.
/// </summary>
public interface IAccessTokenReader
{
    /// <summary>
    /// Creates the principal for the supplied tokens. The identity is always authenticated
    /// (<c>AuthenticationType = "Bearer"</c>), even when the payload cannot be decoded.
    /// </summary>
    ClaimsPrincipal CreatePrincipal(TokenSet tokens);
}
