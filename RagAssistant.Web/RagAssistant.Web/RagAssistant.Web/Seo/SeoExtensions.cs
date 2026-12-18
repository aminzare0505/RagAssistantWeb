using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RagAssistant.Web.Seo;

public static class SeoExtensions
{
    /// <summary>Registers the <see cref="SeoOptions"/> configuration and <see cref="SeoService"/>.</summary>
    public static IServiceCollection AddRagAssistantSeo(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<SeoOptions>(configuration.GetSection(SeoOptions.SectionName));
        services.TryAddSingleton<SeoService>();

        return services;
    }
}
