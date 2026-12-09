using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Web.Components.Pages;

namespace RagAssistant.Web.Tests;

/// <summary>
/// Renders the sign-in page with the framework's static renderer so that the
/// markup (fields, toggle, submit button) is verified without a browser.
/// </summary>
public sealed class LoginPageTests
{
    [Fact]
    public async Task Login_page_renders_the_username_and_password_fields()
    {
        var html = await RenderLoginAsync();

        Assert.Contains("id=\"username\"", html, StringComparison.Ordinal);
        Assert.Contains("autocomplete=\"username\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"password\"", html, StringComparison.Ordinal);
        Assert.Contains("type=\"password\"", html, StringComparison.Ordinal);
        Assert.Contains("autocomplete=\"current-password\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_page_renders_the_password_toggle_and_the_submit_button()
    {
        var html = await RenderLoginAsync();

        Assert.Contains("password-toggle", html, StringComparison.Ordinal);
        Assert.Contains("aria-pressed=\"false\"", html, StringComparison.Ordinal);
        Assert.Contains("type=\"submit\"", html, StringComparison.Ordinal);
        Assert.Contains("ورود به سامانه", html, StringComparison.Ordinal);
        Assert.DoesNotContain("spinner-border", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_page_does_not_render_an_error_alert_before_the_first_attempt()
    {
        var html = await RenderLoginAsync();

        Assert.DoesNotContain("auth-alert--error", html, StringComparison.Ordinal);
    }

    private static async Task<string> RenderLoginAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton<NavigationManager>(new TestNavigationManager());
        services.AddScoped<IAuthenticationService, NeverCalledAuthenticationService>();

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<Login>();
            return output.ToHtmlString();
        });
    }

    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager() => Initialize("https://localhost/", "https://localhost/login");

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
        }
    }

    private sealed class NeverCalledAuthenticationService : IAuthenticationService
    {
        public bool IsAuthenticated => false;

        public Task<LoginResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not submit the form.");

        public Task LogoutAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<AuthenticationUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<AuthenticationUser?>(null);

        public Task<bool> RefreshTokenAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
}
