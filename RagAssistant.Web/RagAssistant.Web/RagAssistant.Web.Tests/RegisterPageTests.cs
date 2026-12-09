using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Web.Components.Pages;

namespace RagAssistant.Web.Tests;

/// <summary>
/// Renders the registration page with the framework's static renderer so that the fields and the
/// submit button are verified without a browser.
/// </summary>
public sealed class RegisterPageTests
{
    [Fact]
    public async Task Register_page_renders_the_fields_supported_by_the_api()
    {
        var html = await RenderRegisterAsync();

        Assert.Contains("id=\"register-username\"", html, StringComparison.Ordinal);
        Assert.Contains("autocomplete=\"username\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"register-email\"", html, StringComparison.Ordinal);
        Assert.Contains("type=\"email\"", html, StringComparison.Ordinal);
        Assert.Contains("autocomplete=\"email\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"register-password\"", html, StringComparison.Ordinal);
        Assert.Contains("autocomplete=\"new-password\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"register-confirm-password\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Register_page_renders_the_submit_button_and_links_to_sign_in()
    {
        var html = await RenderRegisterAsync();

        Assert.Contains("type=\"submit\"", html, StringComparison.Ordinal);
        Assert.Contains("ثبت‌نام", html, StringComparison.Ordinal);
        Assert.Contains("href=\"login\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("spinner-border", html, StringComparison.Ordinal);
        Assert.DoesNotContain("auth-alert--error", html, StringComparison.Ordinal);
    }

    private static async Task<string> RenderRegisterAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddScoped<IRegistrationService, NeverCalledRegistrationService>();

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<Register>();
            return output.ToHtmlString();
        });
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("https://localhost/", "https://localhost/register");

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
        }
    }

    private sealed class NeverCalledRegistrationService : IRegistrationService
    {
        public Task<RegistrationResult> RegisterAsync(
            string userName,
            string email,
            string password,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not submit the form.");
    }
}
