namespace RagAssistant.Web.Authentication;

/// <summary>
/// Abstraction over the storage medium that keeps the token set across circuit re-creation
/// (page reload / reconnect). Implementations must never expose tokens to server logs.
/// </summary>
public interface ITokenPersistence
{
    ValueTask<TokenSet?> GetAsync(CancellationToken cancellationToken = default);

    ValueTask SetAsync(TokenSet tokens, CancellationToken cancellationToken = default);

    ValueTask ClearAsync(CancellationToken cancellationToken = default);
}
