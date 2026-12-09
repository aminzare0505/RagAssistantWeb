using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Chat;
using RagAssistant.Web.Documents;

namespace RagAssistant.Web.Tests;

/// <summary>
/// Renders the chat page with the framework's static renderer and fake services, so the sidebar,
/// empty state and permission gating are verified without a browser or a live API.
/// </summary>
public sealed class ChatPageTests
{
    [Fact]
    public async Task The_page_renders_the_sidebar_and_empty_state()
    {
        var html = await RenderAsync(EmptyConversations(), AllPermissions());

        Assert.Contains("Conversations", html, StringComparison.Ordinal);
        Assert.Contains("New chat", html, StringComparison.Ordinal);
        Assert.Contains("No conversations yet", html, StringComparison.Ordinal);
        Assert.Contains("Start the conversation", html, StringComparison.Ordinal);
        Assert.DoesNotContain("alert-warning", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_conversation_is_listed_in_the_sidebar()
    {
        var page = new ChatConversationDtoPagedResult
        {
            Items =
            [
                new ChatConversationDto
                {
                    Id = 7,
                    UserId = 1,
                    Title = "Quarterly report questions",
                    CreatedAt = new DateTimeOffset(2026, 12, 8, 9, 0, 0, TimeSpan.Zero),
                    UpdatedAt = new DateTimeOffset(2026, 12, 8, 9, 5, 0, TimeSpan.Zero),
                },
            ],
            Page = 1,
            PageSize = 50,
            TotalCount = 1,
            TotalPages = 1,
        };

        var html = await RenderAsync(page, AllPermissions());

        Assert.Contains("Quarterly report questions", html, StringComparison.Ordinal);
        Assert.DoesNotContain("No conversations yet", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_reader_without_the_create_permission_does_not_see_the_new_chat_button()
    {
        var html = await RenderAsync(EmptyConversations(), new AuthenticationUser
        {
            UserId = "1",
            UserName = "reader",
            Permissions = [ChatPermissions.Read],
        });

        Assert.Contains("No conversations yet", html, StringComparison.Ordinal);
        Assert.DoesNotContain("New chat", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_user_without_the_read_permission_sees_the_forbidden_notice()
    {
        var service = new FakeChatService();

        var html = await RenderAsync(service, new AuthenticationUser
        {
            UserId = "1",
            UserName = "nobody",
            Permissions = [ChatPermissions.Create],
        });

        Assert.Contains("alert-warning", html, StringComparison.Ordinal);
        Assert.Contains(ChatMessages.Forbidden, html, StringComparison.Ordinal);
        Assert.Equal(0, service.GetConversationsCalls);
    }

    private static ChatConversationDtoPagedResult EmptyConversations() => new()
    {
        Items = [],
        Page = 1,
        PageSize = 50,
        TotalCount = 0,
        TotalPages = 0,
    };

    private static AuthenticationUser AllPermissions() => new()
    {
        UserId = "1",
        UserName = "admin",
        Permissions = [ChatPermissions.Read, ChatPermissions.Create],
    };

    private static async Task<string> RenderAsync(ChatConversationDtoPagedResult page, AuthenticationUser user)
        => await RenderAsync(
            new FakeChatService
            {
                ConversationsResult = ChatResult<ChatConversationDtoPagedResult>.Success(page),
            },
            user);

    private static async Task<string> RenderAsync(FakeChatService service, AuthenticationUser user)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddScoped<IChatService>(_ => service);
        services.AddScoped<IDocumentService>(_ => new ThrowingDocumentService());
        services.AddScoped<IAuthenticationService>(_ => new FakeAuthenticationService(user));
        services.AddSingleton<IJSRuntime>(new DisconnectedJsRuntime());

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<RagAssistant.Web.Components.Pages.Chat.Chat>();
            return output.ToHtmlString();
        });
    }

    private sealed class FakeChatService : IChatService
    {
        public ChatResult<ChatConversationDtoPagedResult> ConversationsResult { get; set; } =
            ChatResult<ChatConversationDtoPagedResult>.Failure("not configured");

        public int GetConversationsCalls { get; private set; }

        public Task<ChatResult<ChatConversationDtoPagedResult>> GetConversationsAsync(
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            GetConversationsCalls++;
            return Task.FromResult(ConversationsResult);
        }

        public Task<ChatResult<ChatDetailsDto>> GetConversationAsync(
            long conversationId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not open a conversation.");

        public IAsyncEnumerable<string> StreamAnswerAsync(
            IReadOnlyList<Conversation> history,
            long? conversationId,
            string? title,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not stream.");
    }

    private sealed class ThrowingDocumentService : IDocumentService
    {
        public Task<DocumentResult<DocumentDtoPagedResult>> GetDocumentsAsync(
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException();

        public Task<DocumentResult<DocumentDto>> GetDocumentAsync(
            int id,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException();

        public Task<DocumentResult<DocumentDto>> UploadAsync(
            DocumentUpload upload,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException();

        public Task<DocumentResult<DocumentDto>> UpdateMetadataAsync(
            int id,
            FileType type,
            string fileName,
            string? collectionName,
            long? sizeInBytes,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException();

        public Task<DocumentResult<bool>> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException();
    }

    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        private readonly AuthenticationUser _user;

        public FakeAuthenticationService(AuthenticationUser user) => _user = user;

        public bool IsAuthenticated => true;

        public Task<LoginResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not sign in.");

        public Task LogoutAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<AuthenticationUser?> GetCurrentUserAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<AuthenticationUser?>(_user);

        public Task<bool> RefreshTokenAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
    }

    private sealed class DisconnectedJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
            => throw new JSDisconnectedException("The circuit is not connected during static rendering.");

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[]? args)
            => throw new JSDisconnectedException("The circuit is not connected during static rendering.");
    }
}
