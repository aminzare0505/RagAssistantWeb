using RagAssistant.Client.Generated;

namespace RagAssistant.Web.Tests.TestSupport;

/// <summary>
/// Minimal <see cref="IClient"/> test double. Only the documents operations are implemented; any
/// other operation fails loudly so a test cannot silently depend on it.
/// </summary>
internal sealed class FakeApiClient : IClient
{
    public Func<string?, int?, int?, CancellationToken, Task<DocumentDtoPagedResultApiResponse>>? OnGetDocuments { get; set; }

    public Func<int, CancellationToken, Task<DocumentDtoApiResponse>>? OnGetDocument { get; set; }

    public Func<FileType?, string?, string?, long?, FileParameter, CancellationToken, Task<DocumentDtoApiResponse>>? OnUpload { get; set; }

    public Func<int, UpdateDocumentRequest?, CancellationToken, Task<DocumentDtoApiResponse>>? OnUpdate { get; set; }

    public Func<int, CancellationToken, Task<BooleanApiResponse>>? OnDelete { get; set; }

    public Func<int?, int?, CancellationToken, Task<ChatConversationDtoPagedResultApiResponse>>? OnGetUserChats { get; set; }

    public Func<long?, int?, int?, CancellationToken, Task<ChatDetailsDtoApiResponse>>? OnGetChatDetails { get; set; }

    public Task<DocumentDtoPagedResultApiResponse> DocumentsGETAsync(
        string? search = null,
        int? page = null,
        int? pageSize = null,
        CancellationToken cancellationToken = default)
        => OnGetDocuments?.Invoke(search, page, pageSize, cancellationToken)
            ?? throw new NotSupportedException("DocumentsGETAsync was not configured.");

    public Task<DocumentDtoApiResponse> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
        => OnGetDocument?.Invoke(id, cancellationToken)
            ?? throw new NotSupportedException("GetByIdAsync was not configured.");
    
     
    public Task<DocumentDtoApiResponse> DocumentsPOSTAsync(
        FileType? type = null,
        string? fileName = null,
        string? collectionName = null,
        long? sizeInBytes = null,
        FileParameter file = null!,
        CancellationToken cancellationToken = default)
        => OnUpload?.Invoke(type, fileName, collectionName, sizeInBytes, file, cancellationToken)
            ?? throw new NotSupportedException("DocumentsPOSTAsync was not configured.");

    public Task<DocumentDtoApiResponse> DocumentsPUTAsync(
        int id,
        UpdateDocumentRequest? body = null,
        CancellationToken cancellationToken = default)
        => OnUpdate?.Invoke(id, body, cancellationToken)
            ?? throw new NotSupportedException("DocumentsPUTAsync was not configured.");

    public Task<BooleanApiResponse> DocumentsDELETEAsync(
        int id,
        CancellationToken cancellationToken = default)
        => OnDelete?.Invoke(id, cancellationToken)
            ?? throw new NotSupportedException("DocumentsDELETEAsync was not configured.");

    public Task<JwtTokenResultApiResponse> LoginAsync(LoginRequest? body = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<JwtTokenResultApiResponse> RefreshAsync(RefreshTokenRequest? body = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<JwtTokenResultApiResponse> LogoutAsync(RefreshTokenRequest? body = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<JwtTokenResultApiResponse> LogoutAllAsync(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<JwtTokenResultApiResponse> ChangePasswordAsync(ChangePasswordDto? body = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task<ChatConversationDtoPagedResultApiResponse> GetUserChatsAsync(int? page = null, int? pageSize = null, CancellationToken cancellationToken = default)
        => OnGetUserChats?.Invoke(page, pageSize, cancellationToken)
            ?? throw new NotSupportedException("GetUserChatsAsync was not configured.");

    public Task<ChatDetailsDtoApiResponse> GetChatDetailsAsync(long? id = null, int? page = null, int? pageSize = null, CancellationToken cancellationToken = default)
        => OnGetChatDetails?.Invoke(id, page, pageSize, cancellationToken)
            ?? throw new NotSupportedException("GetChatDetailsAsync was not configured.");

    public Task ChatStreamAsync(long? conversationId = null, string? title = null, IEnumerable<Conversation>? body = null, CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task TestAsync(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task PublicAsync(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task DocumentsGET3Async(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task DocumentsDELETE2Async(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task WritedocumentsAsync(CancellationToken cancellationToken = default)
        => throw new NotSupportedException();

    public Task DocumentsGET2Async(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
