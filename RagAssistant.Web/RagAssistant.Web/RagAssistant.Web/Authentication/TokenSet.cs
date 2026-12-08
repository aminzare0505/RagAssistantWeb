using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Immutable snapshot of the tokens issued by the RagAssistant API.
/// </summary>
/// <remarks>
/// <para>
/// The type deliberately overrides <see cref="ToString"/>: the compiler generated record
/// implementation would print the access and refresh tokens, which must never end up in logs.
/// </para>
/// <para>
/// The instance is persisted with <c>ProtectedSessionStorage</c>, therefore it must stay
/// JSON-serializable (public init-only properties, no behavior).
/// </para>
/// </remarks>
public sealed record TokenSet
{
    public string AccessToken { get; init; } = string.Empty;

    public string RefreshToken { get; init; } = string.Empty;

    public DateTimeOffset AccessTokenExpiresAtUtc { get; init; }

    public DateTimeOffset RefreshTokenExpiresAtUtc { get; init; }

    public string TokenType { get; init; } = "Bearer";

    public string? RefreshTokenFamilyId { get; init; }

    public bool IsAccessTokenExpired(DateTimeOffset now, TimeSpan skew)
        => AccessTokenExpiresAtUtc <= now + skew;

    public bool IsRefreshTokenExpired(DateTimeOffset now)
        => RefreshTokenExpiresAtUtc <= now;

    /// <summary>
    /// Projects the generated API DTO onto the web-side token snapshot.
    /// </summary>
    public static TokenSet FromResult(JwtTokenResult result, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(result);

        var accessExpiry = result.AccessTokenExpiresAtUtc;

        // Defensive: fall back to the relative lifetime if the absolute value is missing.
        if (accessExpiry <= DateTimeOffset.UnixEpoch && result.ExpiresInSeconds > 0)
        {
            accessExpiry = now.AddSeconds(result.ExpiresInSeconds);
        }

        var refreshExpiry = result.RefreshTokenExpiresAtUtc;
        if (refreshExpiry <= DateTimeOffset.UnixEpoch)
        {
            refreshExpiry = accessExpiry;
        }

        return new TokenSet
        {
            AccessToken = result.AccessToken ?? string.Empty,
            RefreshToken = result.RefreshToken ?? string.Empty,
            AccessTokenExpiresAtUtc = accessExpiry,
            RefreshTokenExpiresAtUtc = refreshExpiry,
            TokenType = string.IsNullOrWhiteSpace(result.TokenType) ? "Bearer" : result.TokenType!,
            RefreshTokenFamilyId = result.RefreshTokenFamilyId,
        };
    }

    public override string ToString()
        => $"TokenSet {{ AccessToken: ***, RefreshToken: ***, AccessTokenExpiresAtUtc: {AccessTokenExpiresAtUtc:O}, RefreshTokenExpiresAtUtc: {RefreshTokenExpiresAtUtc:O} }}";
}
