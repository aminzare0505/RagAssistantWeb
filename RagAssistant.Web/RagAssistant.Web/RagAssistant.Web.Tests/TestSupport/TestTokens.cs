using System.Text;

namespace RagAssistant.Web.Tests.TestSupport;

internal static class TestTokens
{
    /// <summary>Builds a token set whose lifetimes are relative to the supplied clock.</summary>
    public static TokenSet Create(
        FakeTimeProvider clock,
        TimeSpan accessLifetime,
        string accessToken = "access-token",
        string refreshToken = "refresh-token",
        TimeSpan? refreshLifetime = null)
        => new()
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            AccessTokenExpiresAtUtc = clock.UtcNow + accessLifetime,
            RefreshTokenExpiresAtUtc = clock.UtcNow + (refreshLifetime ?? TimeSpan.FromDays(7)),
        };

    /// <summary>
    /// Builds a syntactically valid JWT (header.payload.signature). The signature is a placeholder:
    /// the web layer never validates it, which is exactly what the tests assert.
    /// </summary>
    public static string CreateJwt(string payloadJson)
        => $"{ToBase64Url("{\"alg\":\"HS256\",\"typ\":\"JWT\"}")}.{ToBase64Url(payloadJson)}.signature";

    public static string ToBase64Url(string value)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(value))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
