using System.Net;

namespace RagAssistant.Web.Tests.TestSupport;

/// <summary>
/// Terminal <see cref="HttpMessageHandler"/> used to drive the generated client and the bearer
/// handler without a live server.
/// </summary>
internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
   private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

    public StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
    {
        _handler = handler;
    }

    public List<RecordedRequest> Requests { get; } = [];

    public static HttpResponseMessage Json(HttpStatusCode statusCode, string json)
        => new(statusCode) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Empty(HttpStatusCode statusCode)
        => new(statusCode);

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        lock (Requests)
        {
            Requests.Add(new RecordedRequest(
                request.Method.Method,
                request.RequestUri?.ToString(),
                request.Headers.Authorization?.ToString(),
                body));
        }

        return await _handler(request, cancellationToken);
    }

    internal sealed record RecordedRequest(string Method, string? Uri, string? Authorization, string? Body);
}

/// <summary>In-memory <see cref="ITokenStore"/> for the bearer-handler tests.</summary>
internal sealed class FakeTokenStore : ITokenStore
{
    public TokenSet? CurrentTokens { get; set; }

    public int RefreshCalls { get; private set; }

    public bool RefreshResultSet { get; set; }

    public TokenSet? RefreshResult { get; set; }

    public event Action? TokensChanged;

    public Task RestoreAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<TokenSet?> GetAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CurrentTokens);

    public Task SetAsync(TokenSet tokens, CancellationToken cancellationToken = default)
    {
        CurrentTokens = tokens;
        TokensChanged?.Invoke();
        return Task.CompletedTask;
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        CurrentTokens = null;
        TokensChanged?.Invoke();
        return Task.CompletedTask;
    }

    public Task<string?> GetValidAccessTokenAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CurrentTokens?.AccessToken);

    public Task<TokenSet?> RefreshAsync(CancellationToken cancellationToken = default, bool force = false)
    {
        RefreshCalls++;
        CurrentTokens = RefreshResult;
        return Task.FromResult(RefreshResult);
    }
}
