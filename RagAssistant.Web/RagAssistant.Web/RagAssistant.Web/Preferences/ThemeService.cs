using Microsoft.JSInterop;

namespace RagAssistant.Web.Preferences;

/// <summary>
/// Circuit-scoped light/dark theme selection with browser persistence.
/// </summary>
/// <remarks>
/// <para>
/// The theme is a non-sensitive display preference stored in <c>localStorage</c> under
/// <c>ragassistant.theme</c> by <c>wwwroot/js/preferences.js</c>. Authentication tokens are never
/// written there; they remain server-side and in protected session storage.
/// </para>
/// <para>
/// When no explicit preference exists, the browser's <c>prefers-color-scheme</c> is used as the
/// initial value without persisting it, so the system preference keeps being respected until the
/// user makes an explicit choice.
/// </para>
/// </remarks>
public sealed class ThemeService
{
    public const string Light = "light";
    public const string Dark = "dark";

    private readonly IJSRuntime _js;

    private string _theme = Light;
    private Task? _initializeTask;

    public ThemeService(IJSRuntime js)
    {
        _js = js;
    }

    /// <summary>Raises when the active theme changes.</summary>
    public event Action? Changed;

    public string Theme => _theme;

    public bool IsDark => _theme == Dark;

    /// <summary>
    /// Loads the persisted or system-preferred theme once per circuit. Safe to call repeatedly.
    /// </summary>
    public Task EnsureInitializedAsync() => _initializeTask ??= InitializeCoreAsync();

    public async Task SetThemeAsync(string? theme)
    {
        var normalized = NormalizeTheme(theme);

        if (normalized is null)
        {
            return;
        }

        var changed = !string.Equals(_theme, normalized, StringComparison.Ordinal);

        _theme = normalized;

        try
        {
            await _js.InvokeAsync<string>("ragPreferences.setTheme", normalized);
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (JSDisconnectedException)
        {
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }

    public Task ToggleAsync() => SetThemeAsync(IsDark ? Light : Dark);

    private async Task InitializeCoreAsync()
    {
        string? stored = null;
        string? system = null;

        try
        {
            stored = await _js.InvokeAsync<string?>("ragPreferences.getTheme");
            system = await _js.InvokeAsync<string>("ragPreferences.getSystemTheme");
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (JSDisconnectedException)
        {
        }

        var resolved = NormalizeTheme(stored) ?? NormalizeTheme(system) ?? Light;

        var changed = !string.Equals(_theme, resolved, StringComparison.Ordinal);

        _theme = resolved;

        try
        {
            // Sync the document attribute with the resolved value (the pre-paint script already
            // applied it; this covers a circuit restored after the script could not run).
            await _js.InvokeAsync<string>("ragPreferences.applyTheme", resolved);
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (JSDisconnectedException)
        {
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }

    private static string? NormalizeTheme(string? theme)
    {
        if (string.IsNullOrWhiteSpace(theme))
        {
            return null;
        }

        return theme.Trim().ToLowerInvariant() switch
        {
            Light => Light,
            Dark => Dark,
            _ => null,
        };
    }
}
