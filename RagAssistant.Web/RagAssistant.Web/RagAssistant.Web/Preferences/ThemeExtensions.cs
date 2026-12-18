using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RagAssistant.Web.Preferences;

public static class ThemeExtensions
{
    /// <summary>Registers the circuit-scoped <see cref="ThemeService"/>.</summary>
    public static IServiceCollection AddRagAssistantTheme(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<ThemeService>();

        return services;
    }
}
