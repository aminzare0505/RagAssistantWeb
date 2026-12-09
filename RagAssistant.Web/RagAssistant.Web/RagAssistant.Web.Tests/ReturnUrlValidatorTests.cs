using RagAssistant.Web.Authentication;

namespace RagAssistant.Web.Tests;

public sealed class ReturnUrlValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Sanitize_returns_default_for_missing_value(string? returnUrl)
    {
        Assert.Equal("/home", ReturnUrlValidator.Sanitize(returnUrl));
    }

    [Theory]
    [InlineData("/counter")]
    [InlineData("/documents?page=2")]
    [InlineData("/documents/17#details")]
    public void Sanitize_keeps_local_paths(string returnUrl)
    {
        Assert.Equal(returnUrl, ReturnUrlValidator.Sanitize(returnUrl));
    }

    [Theory]
    [InlineData("https://evil.example/steal")]
    [InlineData("//evil.example/steal")]
    [InlineData("/\\evil.example/steal")]
    [InlineData("\\\\evil.example")]
    [InlineData("javascript:alert(1)")]
    [InlineData("counter")]
    [InlineData("/counter\r\nSet-Cookie: x=y")]
    [InlineData("/login")]
    [InlineData("/login?returnUrl=%2Fcounter")]
    [InlineData("/register")]
    [InlineData("/register?returnUrl=%2Fcounter")]
    public void Sanitize_rejects_unsafe_values(string returnUrl)
    {
        Assert.Equal("/home", ReturnUrlValidator.Sanitize(returnUrl));
    }

    [Fact]
    public void Sanitize_trims_whitespace()
    {
        Assert.Equal("/counter", ReturnUrlValidator.Sanitize("  /counter  "));
    }
}
