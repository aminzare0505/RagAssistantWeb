using System.Security.Claims;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Web.Authentication;
using RagAssistant.Web.Tests.TestSupport;

namespace RagAssistant.Web.Tests;

public sealed class AccessTokenReaderTests
{
    private static readonly AccessTokenReader Reader = new(NullLogger<AccessTokenReader>.Instance);

    private static TokenSet TokenWith(string payloadJson)
        => new() { AccessToken = TestTokens.CreateJwt(payloadJson) };

    [Fact]
    public void CreatePrincipal_maps_the_claims_emitted_by_the_api()
    {
        var principal = Reader.CreatePrincipal(TokenWith("""
            {
              "UserId": "9f1c",
              "preferred_username": "amin",
              "useremail": "amin@example.com",
              "role": "admin",
              "permission": ["documents.read", "documents.create"]
            }
            """));

        Assert.True(principal.Identity?.IsAuthenticated);
        Assert.Equal("9f1c", principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("amin", principal.Identity?.Name);
        Assert.Equal("amin@example.com", principal.FindFirst(ClaimTypes.Email)?.Value);
        Assert.True(principal.IsInRole("admin"));
        Assert.True(principal.HasClaim(AuthenticationClaimTypes.Permission, "documents.read"));
        Assert.True(principal.HasClaim(AuthenticationClaimTypes.Permission, "documents.create"));
    }

    [Fact]
    public void CreatePrincipal_supports_array_roles()
    {
        var principal = Reader.CreatePrincipal(TokenWith("""
            { "sub": "42", "roles": ["admin", "manager"] }
            """));

        Assert.Equal(new[] { "admin", "manager" }, principal.FindAll(ClaimTypes.Role).Select(c => c.Value));
        Assert.Equal("42", principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
    }

    [Fact]
    public void CreatePrincipal_deduplicates_repeated_claims()
    {
        var principal = Reader.CreatePrincipal(TokenWith("""
            { "role": ["admin", "admin"], "permission": ["chat.read", "chat.read"] }
            """));

        Assert.Single(principal.FindAll(ClaimTypes.Role));
        Assert.Single(principal.FindAll(AuthenticationClaimTypes.Permission));
    }

    [Fact]
    public void CreatePrincipal_ignores_protocol_claims()
    {
        var principal = Reader.CreatePrincipal(TokenWith("""
            { "exp": 1893456000, "iat": 1893452400, "iss": "RagAssistant", "aud": "RagAssistant.Api", "preferred_username": "amin" }
            """));

        Assert.DoesNotContain(principal.Claims, c => c.Type is "exp" or "iat" or "iss" or "aud");
        Assert.Equal("amin", principal.Identity?.Name);
    }

    [Fact]
    public void CreatePrincipal_keeps_unknown_claims_untouched()
    {
        var principal = Reader.CreatePrincipal(TokenWith("""
            { "UserId": "1", "department": "finance" }
            """));

        Assert.Equal("finance", principal.FindFirst("department")?.Value);
    }

    [Fact]
    public void CreatePrincipal_is_anonymous_when_the_token_is_not_a_jwt()
    {
        var principal = Reader.CreatePrincipal(new TokenSet { AccessToken = "not-a-jwt" });

        Assert.False(principal.Identity?.IsAuthenticated);
        Assert.Empty(principal.Claims);
    }

    [Fact]
    public void CreatePrincipal_is_anonymous_when_the_payload_has_no_usable_claim()
    {
        var principal = Reader.CreatePrincipal(TokenWith("""{ "exp": 1893456000 }"""));

        Assert.False(principal.Identity?.IsAuthenticated);
        Assert.Empty(principal.Claims);
    }

    [Fact]
    public void CreatePrincipal_is_anonymous_for_an_empty_token()
    {
        var principal = Reader.CreatePrincipal(new TokenSet { AccessToken = string.Empty });

        Assert.False(principal.Identity?.IsAuthenticated);
    }
}
