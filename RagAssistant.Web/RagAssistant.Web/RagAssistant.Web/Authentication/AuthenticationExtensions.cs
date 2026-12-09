using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using RagAssistant.Client.Configuration;
using RagAssistant.Client.Generated;
using RagAssistant.Client.Streaming;
using GeneratedClient = RagAssistant.Client.Generated.Client;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Registers the authentication services of the Blazor application.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Adds token custody, the authentication use cases, the bearer-token handler and the custom
    /// <see cref="AuthenticationStateProvider"/>.
    /// </summary>
    /// <remarks>
    /// Must be called after <c>AddInteractiveServerComponents()</c>: the framework's default
    /// <see cref="AuthenticationStateProvider"/> is replaced by
    /// <see cref="RagAuthenticationStateProvider"/>.
    /// </remarks>
    public static IServiceCollection AddRagAssistantAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);

        // ProtectedSessionStorage is provided by the Blazor Server component services; TryAdd keeps
        // the registration single if the framework already added it.
        services.TryAddScoped<ProtectedSessionStorage>();

        services.TryAddScoped<ITokenPersistence, ProtectedSessionTokenPersistence>();
        services.TryAddScoped<IRefreshTokenApi, RefreshTokenApi>();
        services.TryAddSingleton<IAccessTokenReader, AccessTokenReader>();
        services.TryAddScoped<ITokenStore, SessionTokenStore>();
        services.TryAddScoped<IAuthenticationService, AuthenticationService>();
        services.TryAddScoped<IRegistrationService, RegistrationService>();

        // One HttpClient (and handler chain) per circuit, so the bearer handler can hold the
        // circuit-scoped token store.
        services.TryAddScoped<AuthenticationHeaderHandler>();
        services.TryAddScoped<CircuitHttpClient>(CreateCircuitHttpClient);
        services.TryAddScoped<IClient>(static provider => new GeneratedClient(provider.GetRequiredService<CircuitHttpClient>().Client));
        services.TryAddScoped<IChatStreamingClient>(static provider =>
            new ChatStreamingClient(provider.GetRequiredService<CircuitHttpClient>().StreamingClient));

        services.AddAuthorization();

        // The circuit-local provider replaces the framework one, which cannot see our tokens.
        services.Replace(ServiceDescriptor.Scoped<AuthenticationStateProvider, RagAuthenticationStateProvider>());

        return services;
    }

    private static CircuitHttpClient CreateCircuitHttpClient(IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<ApiClientOptions>>().Value;

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException(
                "Api:BaseUrl must be an absolute URI, for example 'https://localhost:7189/'.");
        }

        var handler = services.GetRequiredService<AuthenticationHeaderHandler>();

        handler.InnerHandler = new SocketsHttpHandler
        {
            // Connections are recycled periodically so DNS changes are picked up on long-lived circuits.
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
        };

        var httpClient = new HttpClient(handler, disposeHandler: true)
        {
            BaseAddress = baseUri,
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds),
        };

        // Streaming responses are not bounded by Api:TimeoutSeconds: the timeout would otherwise
        // cancel a legitimate long-running answer. The request token remains the cancellation
        // mechanism (the Stop button). Both clients share the same handler chain, so the bearer
        // token and refresh behaviour are identical.
        var streamingClient = new HttpClient(handler, disposeHandler: false)
        {
            BaseAddress = baseUri,
            Timeout = Timeout.InfiniteTimeSpan,
        };

        return new CircuitHttpClient(httpClient, streamingClient);
    }
}
