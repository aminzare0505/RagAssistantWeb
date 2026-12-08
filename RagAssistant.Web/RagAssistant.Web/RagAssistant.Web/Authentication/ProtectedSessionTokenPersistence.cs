using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace RagAssistant.Web.Authentication;

/// <summary>
/// Persists the token set in <see cref="ProtectedSessionStorage"/>.
/// </summary>
/// <remarks>
/// <para>
/// The payload is encrypted and authenticated with ASP.NET Core Data Protection keys, so the
/// browser only ever holds ciphertext. Session storage is scoped to the browser tab: closing the
/// tab discards the session, and a copied payload cannot be read as a usable JWT.
/// </para>
/// <para>
/// Plain <c>localStorage</c> is intentionally not used: it survives browser restarts, is shared by
/// every tab and increases the exposure window of a stolen payload.
/// </para>
/// <para>
/// Browser storage requires JavaScript interop, so this type may only be used from an interactive
/// circuit (never during static prerendering). The app shell is registered with
/// <c>prerender: false</c> for exactly that reason.
/// </para>
/// </remarks>
internal sealed class ProtectedSessionTokenPersistence : ITokenPersistence
{
    internal const string StorageKey = "RagAssistant.Web.Authentication.Tokens";

    private readonly ProtectedSessionStorage _storage;

    public ProtectedSessionTokenPersistence(ProtectedSessionStorage storage)
    {
        _storage = storage;
    }

    public async ValueTask<TokenSet?> GetAsync(CancellationToken cancellationToken = default)
    {
        var result = await _storage.GetAsync<TokenSet>(StorageKey);
        return result.Success ? result.Value : null;
    }

    public ValueTask SetAsync(TokenSet tokens, CancellationToken cancellationToken = default)
        => _storage.SetAsync(StorageKey, tokens);

    public ValueTask ClearAsync(CancellationToken cancellationToken = default)
        => _storage.DeleteAsync(StorageKey);
}
