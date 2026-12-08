using RagAssistant.Web.Authentication;
using RagAssistant.Web.Tests.TestSupport;

namespace RagAssistant.Web.Tests;

public sealed class SessionTokenStoreTests
{
    private static SessionTokenStore CreateStore(
        FakeTimeProvider clock,
        FakeTokenPersistence persistence,
        FakeRefreshTokenApi refreshApi)
        => new(persistence, refreshApi, clock);

    [Fact]
    public async Task RestoreAsync_restores_a_persisted_session()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence { Stored = TestTokens.Create(clock, TimeSpan.FromMinutes(15)) };
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.RestoreAsync();

        Assert.NotNull(store.CurrentTokens);
        Assert.Equal("access-token", store.CurrentTokens!.AccessToken);
    }

    [Fact]
    public async Task RestoreAsync_discards_a_session_whose_refresh_token_expired()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence
        {
            Stored = TestTokens.Create(clock, TimeSpan.FromMinutes(15), refreshLifetime: TimeSpan.FromMinutes(-1)),
        };
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.RestoreAsync();

        Assert.Null(store.CurrentTokens);
        Assert.Equal(1, persistence.ClearCalls);
    }

    [Fact]
    public async Task RestoreAsync_keeps_the_app_usable_when_storage_fails()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence { GetError = new InvalidOperationException("JS interop unavailable") };
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.RestoreAsync();

        Assert.Null(store.CurrentTokens);
    }

    [Fact]
    public async Task RestoreAsync_runs_only_once()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.RestoreAsync();
        await store.RestoreAsync();
        await store.GetAsync();

        Assert.Equal(1, persistence.GetCalls);
    }

    [Fact]
    public async Task SetAsync_persists_the_tokens_and_notifies_subscribers()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        var notifications = 0;
        store.TokensChanged += () => notifications++;

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromMinutes(15)));

        Assert.Same(store.CurrentTokens, persistence.Stored);
        Assert.Equal(1, notifications);
    }

    [Fact]
    public async Task SetAsync_keeps_the_in_memory_session_when_persistence_fails()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence { SetError = new InvalidOperationException("storage disabled") };
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromMinutes(15)));

        Assert.NotNull(store.CurrentTokens);
    }

    [Fact]
    public async Task GetValidAccessTokenAsync_returns_the_cached_token_when_it_is_fresh()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var refreshApi = new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null));
        var store = CreateStore(clock, persistence, refreshApi);

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromMinutes(15)));

        Assert.Equal("access-token", await store.GetValidAccessTokenAsync());
        Assert.Equal(0, refreshApi.Calls);
    }

    [Fact]
    public async Task GetValidAccessTokenAsync_returns_null_when_no_session_exists()
    {
        var clock = new FakeTimeProvider();
        var store = CreateStore(
            clock,
            new FakeTokenPersistence(),
            new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        Assert.Null(await store.GetValidAccessTokenAsync());
    }

    [Fact]
    public async Task GetValidAccessTokenAsync_refreshes_a_token_inside_the_expiry_skew()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var rotated = TestTokens.Create(clock, TimeSpan.FromMinutes(15), "access-token-2", "refresh-token-2");
        var refreshApi = new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(rotated));
        var store = CreateStore(clock, persistence, refreshApi);

        // Expires in 30 seconds: inside the 60 seconds skew, so it must be renewed before use.
        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromSeconds(30)));

        Assert.Equal("access-token-2", await store.GetValidAccessTokenAsync());
        Assert.Equal(1, refreshApi.Calls);
        Assert.Same(rotated, persistence.Stored);
    }

    [Fact]
    public async Task GetValidAccessTokenAsync_clears_the_session_when_the_refresh_is_rejected()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromSeconds(-1)));

        Assert.Null(await store.GetValidAccessTokenAsync());
        Assert.Null(store.CurrentTokens);
        Assert.Null(persistence.Stored);
    }

    [Fact]
    public async Task RefreshAsync_force_rotates_even_when_the_access_token_is_valid()
    {
        var clock = new FakeTimeProvider();
        var rotated = TestTokens.Create(clock, TimeSpan.FromMinutes(15), "access-token-2", "refresh-token-2");
        var refreshApi = new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(rotated));
        var store = CreateStore(clock, new FakeTokenPersistence(), refreshApi);

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromMinutes(15)));

        var result = await store.RefreshAsync(force: true);

        Assert.Same(rotated, result);
        Assert.Equal("refresh-token", refreshApi.ReceivedTokens.Single());
    }

    [Fact]
    public async Task RefreshAsync_does_nothing_when_the_token_is_still_valid_and_not_forced()
    {
        var clock = new FakeTimeProvider();
        var refreshApi = new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null));
        var store = CreateStore(clock, new FakeTokenPersistence(), refreshApi);

        var tokens = TestTokens.Create(clock, TimeSpan.FromMinutes(15));
        await store.SetAsync(tokens);

        Assert.Same(tokens, await store.RefreshAsync());
        Assert.Equal(0, refreshApi.Calls);
    }

    [Fact]
    public async Task RefreshAsync_rotates_the_pair_exactly_once_for_concurrent_callers()
    {
        var clock = new FakeTimeProvider();
        var rotated = TestTokens.Create(clock, TimeSpan.FromMinutes(15), "access-token-2", "refresh-token-2");
        var release = new TaskCompletionSource<TokenSet?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var refreshApi = new FakeRefreshTokenApi((_, _) => release.Task);
        var store = CreateStore(clock, new FakeTokenPersistence(), refreshApi);

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromSeconds(-1)));

        var first = store.RefreshAsync();
        var second = store.RefreshAsync();
        var third = store.RefreshAsync();

        await WaitUntilAsync(() => refreshApi.Calls >= 1);
        Assert.False(first.IsCompleted);

        release.SetResult(rotated);

        var results = await Task.WhenAll(first, second, third);

        Assert.Equal(1, refreshApi.Calls);
        Assert.All(results, result => Assert.Same(rotated, result));
    }

    [Fact]
    public async Task RefreshAsync_clears_the_session_when_the_refresh_token_expired()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var refreshApi = new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null));
        var store = CreateStore(clock, persistence, refreshApi);

        await store.SetAsync(TestTokens.Create(
            clock,
            TimeSpan.FromSeconds(-1),
            refreshLifetime: TimeSpan.FromSeconds(-1)));

        Assert.Null(await store.RefreshAsync(force: true));
        Assert.Null(store.CurrentTokens);
        Assert.Equal(0, refreshApi.Calls);
        Assert.Null(persistence.Stored);
    }

    [Fact]
    public async Task ClearAsync_removes_the_session_and_notifies_subscribers()
    {
        var clock = new FakeTimeProvider();
        var persistence = new FakeTokenPersistence();
        var store = CreateStore(clock, persistence, new FakeRefreshTokenApi((_, _) => Task.FromResult<TokenSet?>(null)));

        await store.SetAsync(TestTokens.Create(clock, TimeSpan.FromMinutes(15)));

        var notifications = 0;
        store.TokensChanged += () => notifications++;

        await store.ClearAsync();

        Assert.Null(store.CurrentTokens);
        Assert.Null(persistence.Stored);
        Assert.Equal(1, notifications);
    }

    [Fact]
    public async Task TokenSet_ToString_masks_the_secrets()
    {
        var clock = new FakeTimeProvider();
        var text = TestTokens.Create(clock, TimeSpan.FromMinutes(15)).ToString();

        Assert.DoesNotContain("access-token", text, StringComparison.Ordinal);
        Assert.DoesNotContain("refresh-token", text, StringComparison.Ordinal);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 200 && !condition(); attempt++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition(), "The expected asynchronous state was not reached.");
    }
}
