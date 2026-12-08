using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Web.Authentication;
using RagAssistant.Web.Tests.TestSupport;

namespace RagAssistant.Web.Tests;

public sealed class AuthenticationHeaderHandlerTests
{
    private static (AuthenticationHeaderHandler Handler, FakeTokenStore Store, StubHttpMessageHandler Stub) Create(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> inner)
    {
        var store = new FakeTokenStore();
        var stub = new StubHttpMessageHandler(inner);
        var handler = new AuthenticationHeaderHandler(store, NullLogger<AuthenticationHeaderHandler>.Instance)
        {
            InnerHandler = stub,
        };

        return (handler, store, stub);
    }

    private static TokenSet Tokens(string accessToken)
        => new()
        {
            AccessToken = accessToken,
            RefreshToken = "refresh-token-1",
            AccessTokenExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(15),
            RefreshTokenExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(7),
        };

    private static async Task<HttpResponseMessage> SendAsync(
        AuthenticationHeaderHandler handler,
        HttpRequestMessage request)
    {
        using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
        return await invoker.SendAsync(request, CancellationToken.None);
    }

    [Fact]
    public async Task SendAsync_attaches_the_bearer_token_to_protected_requests()
    {
        var (handler, store, stub) = Create((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.OK)));
        store.CurrentTokens = Tokens("access-token-1");

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/api/documents");
        using var response = await SendAsync(handler, request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var recorded = Assert.Single(stub.Requests);
        Assert.Equal("Bearer access-token-1", recorded.Authorization);
    }

    [Fact]
    public async Task SendAsync_does_not_attach_a_token_to_the_sign_in_endpoint()
    {
        var (handler, store, stub) = Create((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.OK)));
        store.CurrentTokens = Tokens("access-token-1");

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.test/api/auth/login")
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
        };

        using var response = await SendAsync(handler, request);

        Assert.Null(Assert.Single(stub.Requests).Authorization);
    }

    [Fact]
    public async Task SendAsync_sends_anonymous_requests_without_an_authorization_header()
    {
        var (handler, _, stub) = Create((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.OK)));

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/api/documents");
        using var response = await SendAsync(handler, request);

        Assert.Null(Assert.Single(stub.Requests).Authorization);
    }

    [Fact]
    public async Task SendAsync_refreshes_and_replays_the_request_once_after_a_401()
    {
        var calls = 0;
        var (handler, store, stub) = Create((_, _) =>
        {
            calls++;
            return Task.FromResult(calls == 1
                ? StubHttpMessageHandler.Empty(HttpStatusCode.Unauthorized)
                : StubHttpMessageHandler.Empty(HttpStatusCode.OK));
        });

        store.CurrentTokens = Tokens("access-token-1");
        store.RefreshResult = Tokens("access-token-2");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.test/api/chat")
        {
            Content = new StringContent("{\"prompt\":\"hi\"}", System.Text.Encoding.UTF8, "application/json"),
        };

        using var response = await SendAsync(handler, request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, store.RefreshCalls);
        Assert.Equal(2, stub.Requests.Count);
        Assert.Equal("Bearer access-token-1", stub.Requests[0].Authorization);
        Assert.Equal("Bearer access-token-2", stub.Requests[1].Authorization);
        Assert.Equal(stub.Requests[0].Body, stub.Requests[1].Body);
    }

    [Fact]
    public async Task SendAsync_returns_the_401_when_the_refresh_fails()
    {
        var (handler, store, stub) = Create((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.Unauthorized)));

        store.CurrentTokens = Tokens("access-token-1");
        store.RefreshResult = null;

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.test/api/documents");
        using var response = await SendAsync(handler, request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(1, store.RefreshCalls);
        Assert.Single(stub.Requests);
    }

    [Fact]
    public async Task SendAsync_does_not_replay_a_streaming_upload()
    {
        var calls = 0;
        var (handler, store, stub) = Create((_, _) =>
        {
            calls++;
            return Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.Unauthorized));
        });

        store.CurrentTokens = Tokens("access-token-1");
        store.RefreshResult = Tokens("access-token-2");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.test/api/documents")
        {
            Content = new StreamContent(new MemoryStream([1, 2, 3])),
        };
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");

        using var response = await SendAsync(handler, request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(1, store.RefreshCalls);
        Assert.Single(stub.Requests);
        Assert.Equal(1, calls);
    }
}
