using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace RagAssistant.Web.Localization;

/// <summary>
/// Holds the circuit-scoped language selection and resolves localized strings from the
/// shared resource files.
/// </summary>
/// <remarks>
/// <para>
/// The selected culture is applied to the current async flow only for the duration of a lookup,
/// so in a multi-user server process one circuit never changes the culture seen by another.
/// </para>
/// <para>
/// Missing keys fall back to the neutral (English) resource file and then to the key itself; they
/// never throw at runtime.
/// </para>
/// </remarks>
public sealed class LocalizationService
{
    public const string Persian = "fa";
    public const string English = "en";

    private readonly IStringLocalizer<SharedResources> _localizer;
    private readonly IJSRuntime _js;

    private string _language = Persian;
    private CultureInfo _culture = CultureInfo.GetCultureInfo("fa-IR");
    private Task? _initializeTask;

    public LocalizationService(IStringLocalizer<SharedResources> localizer, IJSRuntime js)
    {
        _localizer = localizer;
        _js = js;
    }

    /// <summary>Raises when the selected language or direction changes.</summary>
    public event Action? Changed;

    /// <summary>Active UI language code (<c>fa</c> or <c>en</c>).</summary>
    public string Language => _language;

    /// <summary>Text direction for the active language (<c>rtl</c> or <c>ltr</c>).</summary>
    public string Direction => _language == English ? "ltr" : "rtl";

    public bool IsRightToLeft => Direction == "rtl";

    public CultureInfo Culture => _culture;

    public LocalizedString this[string key] => Lookup(key);

    public LocalizedString this[string key, params object[] arguments] => Lookup(key, arguments);

    /// <summary>Convenience accessor for a formatted or plain string value.</summary>
    public string Get(string key) => Lookup(key).Value;

    public string Get(string key, params object[] arguments) => Lookup(key, arguments).Value;

    /// <summary>
    /// Resolves a key for an explicit language without changing the active circuit language.
    /// Used by static-shell components that render both languages and switch via the document
    /// language attribute.
    /// </summary>
    public string GetForLanguage(string key, string? language, params object[] arguments)
    {
        var normalized = NormalizeLanguage(language) ?? Persian;
        return Lookup(key, CultureFor(normalized), arguments).Value;
    }

    /// <summary>
    /// Loads the persisted language once per circuit. Safe to call repeatedly.
    /// </summary>
    public Task EnsureInitializedAsync() => _initializeTask ??= InitializeCoreAsync();

    public async Task SetLanguageAsync(string? language)
    {
        var normalized = NormalizeLanguage(language);

        if (normalized is null)
        {
            return;
        }

        var changed = !string.Equals(_language, normalized, StringComparison.Ordinal);

        _language = normalized;
        _culture = CultureFor(normalized);

        try
        {
            await _js.InvokeAsync<string>("ragPreferences.setLanguage", normalized);
        }
        catch (JSException)
        {
            // The selection still applies for this circuit when storage is unavailable.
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

    private async Task InitializeCoreAsync()
    {
        string? stored = null;

        try
        {
            stored = await _js.InvokeAsync<string?>("ragPreferences.getLanguage");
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

        var normalized = NormalizeLanguage(stored);

        if (normalized is null)
        {
            return;
        }

        var changed = !string.Equals(_language, normalized, StringComparison.Ordinal);

        _language = normalized;
        _culture = CultureFor(normalized);

        try
        {
            await _js.InvokeAsync<string>("ragPreferences.applyLanguage", normalized);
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

    private LocalizedString Lookup(string key, params object[] arguments)
        => Lookup(key, _culture, arguments);

    private LocalizedString Lookup(string key, CultureInfo culture, object[] arguments)
    {
        var previousUiCulture = CultureInfo.CurrentUICulture;
        var previousCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;

            return arguments.Length == 0
                ? _localizer[key]
                : _localizer[key, arguments];
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static string? NormalizeLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return null;
        }

        var code = language.Trim().ToLowerInvariant();

        return code switch
        {
            Persian or "fa-ir" => Persian,
            English or "en-us" or "en-gb" => English,
            _ => null,
        };
    }

    private static CultureInfo CultureFor(string language)
        => CultureInfo.GetCultureInfo(language == English ? "en-US" : "fa-IR");
}
