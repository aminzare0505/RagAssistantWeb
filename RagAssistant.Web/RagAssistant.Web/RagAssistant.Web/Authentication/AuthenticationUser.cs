using System.Security.Claims;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Read-only projection of the authenticated user, built from the claims contained in the access
/// token issued by the RagAssistant API.
/// </summary>
/// <remarks>
/// The API exposes no user-information endpoint, therefore this projection contains exactly what
/// the token carries: nothing is inferred and no claim is invented.
/// </remarks>
public sealed record AuthenticationUser
{
    public required string UserId { get; init; }

    public required string UserName { get; init; }

    public string? Email { get; init; }

    public IReadOnlyList<string> Roles { get; init; } = [];

    public IReadOnlyList<string> Permissions { get; init; } = [];

    /// <summary>Name suitable for the UI, falling back to the e-mail address and then the user id.</summary>
    public string DisplayName
        => !string.IsNullOrWhiteSpace(UserName) ? UserName
            : !string.IsNullOrWhiteSpace(Email) ? Email!
            : !string.IsNullOrWhiteSpace(UserId) ? UserId
            : "User";

    /// <summary>Initials used by the user chip in the navigation bar.</summary>
    public string Initials
    {
        get
        {
            var name = DisplayName.Trim();

            if (name.Length == 0)
            {
                return "?";
            }

            var parts = name.Split([' ', '.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length >= 2)
            {
                return string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[1][0]));
            }

            return char.ToUpperInvariant(name[0]).ToString();
        }
    }

    public bool HasPermission(string permission)
        => Permissions.Contains(permission, StringComparer.Ordinal);

    public static AuthenticationUser FromPrincipal(ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        return new AuthenticationUser
        {
            UserId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty,
            UserName = principal.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty,
            Email = principal.FindFirst(ClaimTypes.Email)?.Value,
            Roles = principal.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .ToArray(),
            Permissions = principal.FindAll(AuthenticationClaimTypes.Permission)
                .Select(claim => claim.Value)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.Ordinal)
                .ToArray(),
        };
    }
}
