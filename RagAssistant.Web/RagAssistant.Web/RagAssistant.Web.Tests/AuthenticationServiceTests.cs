using System.Globalization;
using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Web.Authentication;
using RagAssistant.Web.Tests.TestSupport;
using GeneratedClient = RagAssistant.Client.Generated.Client;

namespace RagAssistant.Web.Tests;

public sealed class AuthenticationServiceTests
{
    private const string UserPayload = """
        { "UserId": "u-1", "preferred_username": "amin", "useremail": "amin@example.com", "role": "admin", "permission": ["documents.read"] }
        """;

    private sealed record Harness(
        AuthenticationService Service,
        SessionTokenStore Store,
        FakeTokenPersistence Persistence,
        FakeTimeProvider Clock,
        StubHttpMessageHandler Handler);

    private static Harness Create(StubHttpMessageHandler handler)
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var store = new SessionTokenStore(
            persistence,
            new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)),
            clock);

        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        var client = new GeneratedClient(httpClient);
        var service = new AuthenticationService(
            client,
            store,
            new AccessTokenReader(NullLogger<AccessTokenReader>.Instance),
            clock);

        return new Harness(service, store, persistence, clock, handler);
    }

    private static string SuccessJson(FakeTimeProvider clock)
    {
        var accessToken = TestTokens.CreateJwt(UserPayload);
        var accessExpiry = (clock.UtcNow + TimeSpan.FromMinutes(15)).ToString("O", CultureInfo.InvariantCulture);
        var refreshExpiry = (clock.UtcNow + TimeSpan.FromDays(7)).ToString("O", CultureInfo.InvariantCulture);

        return $$"""
            {
              "isSuccess": true,
              "value": {
                "accessToken": "{{accessToken}}",
                "refreshToken": "refresh-token-1",
                "accessTokenExpiresAtUtc": "{{accessExpiry}}",
                "refreshTokenExpiresAtUtc": "{{refreshExpiry}}",
                "expiresInSeconds": 900,
                "tokenType": "Bearer",
                "refreshTokenFamilyId": "family-1"
              },
              "message": "ok",
              "errors": [],
              "statusCode": 200
            }
            """;
    }

    [Fact]
    public async Task LoginAsync_stores_the_tokens_and_projects_the_user_from_the_token()
    {
        FakeTimeProvider? clock = null;
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Json(HttpStatusCode.OK, SuccessJson(clock!)))));
        clock = harness.Clock;

        var result = await harness.Service.LoginAsync("amin", "secret");

        Assert.True(result.Succeeded);
        Assert.Null(result.ErrorMessage);
        Assert.NotNull(result.User);
        Assert.Equal("amin", result.User!.UserName);
        Assert.Equal("amin@example.com", result.User.Email);
        Assert.Equal(new[] { "admin" }, result.User.Roles);
        Assert.Equal(new[] { "documents.read" }, result.User.Permissions);
        Assert.True(result.User.HasPermission("documents.read"));

        Assert.NotNull(harness.Store.CurrentTokens);
        Assert.Equal("refresh-token-1", harness.Store.CurrentTokens!.RefreshToken);
        Assert.Same(harness.Store.CurrentTokens, harness.Persistence.Stored);
    }

    [Fact]
    public async Task LoginAsync_sends_the_username_and_password_in_the_generated_dto()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.NoContent))));

        await harness.Service.LoginAsync("  amin  ", "secret");

        var request = Assert.Single(harness.Handler.Requests);
        Assert.Equal("POST", request.Method);
        Assert.EndsWith("api/auth/login", request.Uri, StringComparison.Ordinal);
        Assert.Contains("\"username\":\"amin\"", request.Body, StringComparison.Ordinal);
        Assert.Contains("\"password\":\"secret\"", request.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoginAsync_requires_a_username_and_a_password_without_calling_the_api()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.NoContent))));

        var noUsername = await harness.Service.LoginAsync("   ", "secret");
        var noPassword = await harness.Service.LoginAsync("amin", string.Empty);

        Assert.False(noUsername.Succeeded);
        Assert.Equal(AuthenticationMessages.UsernameRequired, noUsername.ErrorMessage);
        Assert.False(noPassword.Succeeded);
        Assert.Equal(AuthenticationMessages.PasswordRequired, noPassword.ErrorMessage);
        Assert.Empty(harness.Handler.Requests);
    }

    [Theory]
    [InlineData(204, AuthenticationMessages.InvalidCredentials)]
    [InlineData(400, AuthenticationMessages.BadRequest)]
    [InlineData(401, AuthenticationMessages.InvalidCredentials)]
    [InlineData(403, AuthenticationMessages.Forbidden)]
    [InlineData(429, AuthenticationMessages.TooManyRequests)]
    [InlineData(500, AuthenticationMessages.ServerError)]
    [InlineData(503, AuthenticationMessages.ServerError)]
    public async Task LoginAsync_maps_unexpected_status_codes_to_safe_messages(int statusCode, string expected)
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty((HttpStatusCode)statusCode))));

        var result = await harness.Service.LoginAsync("amin", "secret");

        Assert.False(result.Succeeded);
        Assert.Equal(expected, result.ErrorMessage);
        Assert.Null(harness.Store.CurrentTokens);
    }

    [Fact]
    public async Task LoginAsync_honours_a_failure_envelope_returned_with_http_200()
    {
        const string body = """
            { "isSuccess": false, "value": null, "message": "Invalid refresh token.", "errors": [], "statusCode": 401 }
            """;

        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Json(HttpStatusCode.OK, body))));

        var result = await harness.Service.LoginAsync("amin", "secret");

        Assert.False(result.Succeeded);
        Assert.Equal(AuthenticationMessages.InvalidCredentials, result.ErrorMessage);
    }

    [Fact]
    public async Task LoginAsync_reports_a_network_failure()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException(HttpRequestError.ConnectionError, "connection refused")));

        var result = await harness.Service.LoginAsync("amin", "secret");

        Assert.False(result.Succeeded);
        Assert.Equal(AuthenticationMessages.NetworkError, result.ErrorMessage);
    }

    [Fact]
    public async Task LoginAsync_reports_a_timeout()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            throw new TaskCanceledException("The request timed out.")));

        var result = await harness.Service.LoginAsync("amin", "secret");

        Assert.False(result.Succeeded);
        Assert.Equal(AuthenticationMessages.Timeout, result.ErrorMessage);
    }

    [Fact]
    public async Task LogoutAsync_clears_the_local_session_when_the_server_rejects_the_call()
    {
        const string body = """
            { "isSuccess": false, "value": null, "message": "Unauthorized", "errors": [], "statusCode": 401 }
            """;

        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Json(HttpStatusCode.OK, body))));

        await harness.Store.SetAsync(TestTokens.Create(harness.Clock, TimeSpan.FromMinutes(15)));
        await harness.Service.LogoutAsync();

        Assert.Null(harness.Store.CurrentTokens);
        Assert.Null(harness.Persistence.Stored);
        Assert.Single(harness.Handler.Requests);
    }

    [Fact]
    public async Task LogoutAsync_clears_the_local_session_when_the_api_is_unreachable()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            throw new HttpRequestException(HttpRequestError.ConnectionError, "connection refused")));

        await harness.Store.SetAsync(TestTokens.Create(harness.Clock, TimeSpan.FromMinutes(15)));
        await harness.Service.LogoutAsync();

        Assert.Null(harness.Store.CurrentTokens);
    }

    [Fact]
    public async Task GetCurrentUserAsync_returns_null_for_an_anonymous_user()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.OK))));

        Assert.Null(await harness.Service.GetCurrentUserAsync());
        Assert.False(harness.Service.IsAuthenticated);
    }

    [Fact]
    public async Task RefreshTokenAsync_reports_failure_when_there_is_no_session()
    {
        var harness = Create(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(StubHttpMessageHandler.Empty(HttpStatusCode.OK))));

        Assert.False(await harness.Service.RefreshTokenAsync());
    }
}
