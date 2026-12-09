namespace RagAssistant.Web.Authentication;

/// <summary>
/// Owns the <see cref="HttpClient"/> of a single Blazor circuit.
/// </summary>
/// <remarks>
/// The client cannot be registered through <c>IHttpClientFactory</c>: the factory pools
/// <see cref="System.Net.Http.DelegatingHandler"/> instances globally, so a handler that carries
/// the circuit's credentials would be shared between users. The circuit-scoped client is disposed
/// together with the circuit scope (and with it the handler chain and its connection pool).
/// </remarks>
internal sealed class CircuitHttpClient : IDisposable
{
    public CircuitHttpClient(HttpClient client, HttpClient streamingClient)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(streamingClient);

        Client = client;
        StreamingClient = streamingClient;
    }

    public HttpClient Client { get; }

    /// <summary>
    /// Client for long-running streaming requests. It shares the handler chain and base address of
    /// <see cref="Client"/> but has no total timeout, because a model answer can legitimately take
    /// longer than <c>Api:TimeoutSeconds</c>. Cancellation is driven by the request token.
    /// </summary>
    public HttpClient StreamingClient { get; }

    public void Dispose()
    {
        // The streaming client does not own the handler; disposing the primary client disposes it.
        StreamingClient.Dispose();
        Client.Dispose();
    }
}
