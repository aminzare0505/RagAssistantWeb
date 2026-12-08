namespace RagAssistant.Web.Authentication;

/// <summary>
/// Claim types that the RagAssistant API is known to emit and that are not covered by
/// <see cref="System.Security.Claims.ClaimTypes"/>.
/// </summary>
/// <remarks>
/// The values mirror the constants used by the API's token service. They are used for display and
/// navigation only; the API remains the authority for authorization.
/// </remarks>
public static class AuthenticationClaimTypes
{
    /// <summary>Fine-grained permission claim emitted by the API (for example <c>documents.read</c>).</summary>
    public const string Permission = "permission";

    /// <summary>Identity claim emitted by the API for the user identifier.</summary>
    public const string UserId = "UserId";
}
