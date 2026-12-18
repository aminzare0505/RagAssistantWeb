using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RagAssistant.Web.Localization;

public static class LocalizationExtensions
{
    /// <summary>
    /// Registers .NET localization (resource files under <c>Resources/</c>) and the
    /// circuit-scoped <see cref="LocalizationService"/>.
    /// </summary>
    public static IServiceCollection AddRagAssistantLocalization(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.TryAddScoped<LocalizationService>();

        return services;
    }
}
