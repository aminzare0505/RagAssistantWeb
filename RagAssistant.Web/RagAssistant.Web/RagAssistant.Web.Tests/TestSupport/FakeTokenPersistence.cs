namespace RagAssistant.Web.Tests.TestSupport;

internal sealed class FakeTokenPersistence : ITokenPersistence
{
    public TokenSet? Stored { get; set; }

    public int GetCalls { get; private set; }

    public int SetCalls { get; private set; }

    public int ClearCalls { get; private set; }

    public Exception? GetError { get; set; }

    public Exception? SetError { get; set; }

    public ValueTask<TokenSet?> GetAsync(CancellationToken cancellationToken = default)
    {
        GetCalls++;

        if (GetError is not null)
        {
            throw GetError;
        }

        return ValueTask.FromResult(Stored);
    }

    public ValueTask SetAsync(TokenSet tokens, CancellationToken cancellationToken = default)
    {
        SetCalls++;

        if (SetError is not null)
        {
            throw SetError;
        }

        Stored = tokens;
        return ValueTask.CompletedTask;
    }

    public ValueTask ClearAsync(CancellationToken cancellationToken = default)
    {
        ClearCalls++;
        Stored = null;
        return ValueTask.CompletedTask;
    }
}
