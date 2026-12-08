namespace RagAssistant.Web.Tests.TestSupport;

internal sealed class FakeRefreshTokenApi : IRefreshTokenApi
{
    private readonly Func<string, CancellationToken, Task<TokenSet?>> _handler;

    public FakeRefreshTokenApi(Func<string, CancellationToken, Task<TokenSet?>> handler)
    {
        _handler = handler;
    }

    public int Calls => _calls;

    private int _calls;

    public List<string> ReceivedTokens { get; } = [];

    public Task<TokenSet?> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _calls);

        lock (ReceivedTokens)
        {
            ReceivedTokens.Add(refreshToken);
        }

        return _handler(refreshToken, cancellationToken);
    }
}
