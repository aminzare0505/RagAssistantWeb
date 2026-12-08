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
    public CircuitHttpClient(HttpClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        Client = client;
    }

    public HttpClient Client { get; }

    public void Dispose() => Client.Dispose();
}
