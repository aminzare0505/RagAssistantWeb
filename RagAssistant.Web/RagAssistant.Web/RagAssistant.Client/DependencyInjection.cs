using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RagAssistant.Client.Configuration;

namespace RagAssistant.Client;

/// <summary>
/// Registration of the RagAssistant API client infrastructure.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Binds <see cref="ApiClientOptions"/> from the <c>Api</c> configuration section (validated
    /// eagerly so a misconfigured deployment fails at startup) and registers the token-free
    /// <see cref="HttpClient"/> used for refresh-token calls.
    /// </summary>
    /// <remarks>
    /// The authenticated <c>IClient</c> is registered by the host (<c>AddRagAssistantAuthentication</c>),
    /// because its <see cref="System.Net.Http.DelegatingHandler"/> needs the per-circuit token store.
    /// Handlers created by <see cref="IHttpClientFactory"/> are pooled and must not capture
    /// circuit-scoped state.
    /// </remarks>
    public static IServiceCollection AddRagAssistantApiClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(ApiClientOptions.SectionName);
        var options = section.Get<ApiClientOptions>()
            ?? throw new InvalidOperationException("The 'Api' configuration section is missing.");

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException(
                "Api:BaseUrl must be an absolute URI, for example 'https://localhost:7189/'.");
        }

        if (options.TimeoutSeconds <= 0)
        {
            throw new InvalidOperationException("Api:TimeoutSeconds must be a positive number of seconds.");
        }

        services.Configure<ApiClientOptions>(section);

        var timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        // Refresh channel: no authentication handler, therefore no dependency on the token store.
        services.AddHttpClient(
            ApiClientNames.Refresh,
            httpClient =>
            {
                httpClient.BaseAddress = baseUri;
                httpClient.Timeout = timeout;
            });

        return services;
    }
}
