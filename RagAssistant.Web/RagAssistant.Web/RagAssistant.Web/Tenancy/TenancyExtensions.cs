using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RagAssistant.Web.Tenancy;

public static class TenancyExtensions
{
    public static IServiceCollection AddRagAssistantTenancy(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<TenantSelectionState>();
        services.TryAddScoped<ITenantSelection>(static provider =>
            provider.GetRequiredService<TenantSelectionState>());
        services.TryAddScoped<ITenantContext, TenantContextService>();

        return services;
    }
}
