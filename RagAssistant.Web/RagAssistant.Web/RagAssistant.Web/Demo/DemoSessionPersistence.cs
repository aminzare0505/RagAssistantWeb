using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace RagAssistant.Web.Demo;

internal sealed record DemoPersistedSession(
    string Token,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    int Status,
    bool IsActive,
    DateTimeOffset? ClosedAtUtc,
    DateTimeOffset? LastActivityAtUtc);

public sealed class DemoSessionPersistence
{
    internal const string StorageKey = "RagAssistant.Web.DemoSession";

    private readonly ProtectedSessionStorage _storage;

    public DemoSessionPersistence(ProtectedSessionStorage storage)
    {
        _storage = storage;
    }

    internal async ValueTask<DemoPersistedSession?> GetAsync(CancellationToken cancellationToken = default)
    {
        var result = await _storage.GetAsync<DemoPersistedSession>(StorageKey);
        return result.Success ? result.Value : null;
    }

    internal ValueTask SetAsync(DemoPersistedSession session, CancellationToken cancellationToken = default)
        => _storage.SetAsync(StorageKey, session);

    internal ValueTask ClearAsync(CancellationToken cancellationToken = default)
        => _storage.DeleteAsync(StorageKey);
}
