using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RagAssistant.Web.Demo;

public static class DemoExtensions
{
    public static IServiceCollection AddRagAssistantDemo(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<DemoSessionPersistence>();
        services.TryAddScoped<IDemoSessionState, DemoSessionState>();
        services.TryAddScoped<IDemoSessionService, DemoSessionService>();

        return services;
    }
}
