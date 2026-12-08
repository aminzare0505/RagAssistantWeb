using System.Security.Claims;
using System.Text.Json;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Reads the JWT payload produced by the RagAssistant API and turns it into a
/// <see cref="ClaimsPrincipal"/>.
/// </summary>
/// <remarks>
/// <para>
/// The API exposes no user-information endpoint, therefore the only source of user identity is the
/// access token itself. The signature is <b>not</b> validated here: the token is received by the
/// web server over TLS directly from the API and is only used for display purposes. The API remains
/// the single authority for authorization; nothing in this class may be treated as a security
/// boundary.
/// </para>
/// <para>
/// No claim is invented: the payload is copied as-is and only the well-known claim names are mapped
/// to their <see cref="ClaimTypes"/> equivalents so that <c>User.Identity.Name</c>,
/// <c>User.IsInRole(...)</c> and <c>User.HasClaim("permission", ...)</c> work.
/// </para>
/// </remarks>
public sealed class AccessTokenReader : IAccessTokenReader
{
    internal const string PermissionClaimType = AuthenticationClaimTypes.Permission;

    private const string AuthenticationType = "Bearer";

    private static readonly HashSet<string> IgnoredPayloadNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "nbf", "exp", "iat", "iss", "aud", "jti",
    };

    private readonly ILogger<AccessTokenReader> _logger;

    public AccessTokenReader(ILogger<AccessTokenReader> logger)
    {
        _logger = logger;
    }

    public ClaimsPrincipal CreatePrincipal(TokenSet tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        var claims = new List<Claim>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        using var payload = TryReadPayload(tokens.AccessToken);

        if (payload is null)
        {
            if (!string.IsNullOrWhiteSpace(tokens.AccessToken))
            {
                _logger.LogWarning(
                    "The access token payload could not be decoded; the user identity will contain no claims.");
            }
        }
        else if (payload.RootElement.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in payload.RootElement.EnumerateObject())
            {
                AddClaimValues(property, claims, seen);
            }
        }

        // Without a single readable claim the token cannot be trusted to represent a user, so the
        // identity is left unauthenticated and the user is treated as anonymous.
        var identity = new ClaimsIdentity(
            claims,
            claims.Count == 0 ? null : AuthenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role);

        return new ClaimsPrincipal(identity);
    }

    private static void AddClaimValues(JsonProperty property, List<Claim> claims, HashSet<string> seen)
    {
        if (IgnoredPayloadNames.Contains(property.Name))
        {
            return;
        }

        var claimType = MapClaimType(property.Name);

        switch (property.Value.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in property.Value.EnumerateArray())
                {
                    AddClaim(claimType, ReadScalar(item), claims, seen);
                }

                break;

            case JsonValueKind.Object:
                AddClaim(claimType, property.Value.GetRawText(), claims, seen);
                break;

            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                break;

            default:
                AddClaim(claimType, ReadScalar(property.Value), claims, seen);
                break;
        }
    }

    private static void AddClaim(string type, string value, List<Claim> claims, HashSet<string> seen)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (seen.Add(type + "|" + value))
        {
            claims.Add(new Claim(type, value));
        }
    }

    private static string ReadScalar(JsonElement element)
        => element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => bool.TrueString,
            JsonValueKind.False => bool.FalseString,
            _ => element.GetRawText(),
        };

    private static string MapClaimType(string payloadName)
        => payloadName switch
        {
            // Identity: the API emits "UserId" and, when present, the standard "sub" style claims.
            "sub" or "nameid" or "UserId" or "userid" => ClaimTypes.NameIdentifier,
            "preferred_username" or "unique_name" or "name" or "username" => ClaimTypes.Name,
            "useremail" or "email" or "upn" => ClaimTypes.Email,
            "role" or "roles" or ClaimTypes.Role => ClaimTypes.Role,
            "permission" or "permissions" => PermissionClaimType,
            _ => payloadName,
        };

    private static JsonDocument? TryReadPayload(string accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        var parts = accessToken.Split('.');
        if (parts.Length < 2)
        {
            return null;
        }

        try
        {
            var bytes = DecodeBase64Url(parts[1]);
            return bytes.Length == 0 ? null : JsonDocument.Parse(bytes);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or JsonException)
        {
            return null;
        }
    }

    private static byte[] DecodeBase64Url(string value)
    {
        var normalized = value.Replace('-', '+').Replace('_', '/');

        switch (normalized.Length % 4)
        {
            case 2:
                normalized += "==";
                break;
            case 3:
                normalized += "=";
                break;
            case 1:
                return Array.Empty<byte>();
        }

        return Convert.FromBase64String(normalized);
    }
}
