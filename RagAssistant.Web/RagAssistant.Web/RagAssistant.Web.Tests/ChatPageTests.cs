using System.Net;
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

        Assert.Contains("dir=\"rtl\"", html, StringComparison.Ordinal);
        Assert.Contains("گفتگوها", html, StringComparison.Ordinal);
        Assert.Contains("گفتگوی جدید", html, StringComparison.Ordinal);
        Assert.Contains("هنوز گفتگویی ندارید", html, StringComparison.Ordinal);
        Assert.Contains("گفتگو را شروع کنید", html, StringComparison.Ordinal);
        Assert.DoesNotContain("alert-warning", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_composer_offers_document_selection_in_general_mode()
    {
        var html = await RenderAsync(EmptyConversations(), AllPermissions());

        // The picker and the "general chat" mode indicator are part of the composer, but the
        // document list is only fetched when the picker is opened.
        Assert.Contains("افزودن سند", html, StringComparison.Ordinal);
        Assert.Contains("گفتگوی عمومی", html, StringComparison.Ordinal);
        Assert.Contains("id=\"chat-input\"", html, StringComparison.Ordinal);
        // The panel id also appears in the toggle's aria-controls attribute, so assert on the
        // rendered popover element instead of the raw id.
        Assert.DoesNotContain("id=\"chat-document-panel\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_composer_offers_the_operation_selector_with_auto_selected()
    {
        var html = await RenderAsync(EmptyConversations(), AllPermissions());

        // The selector is part of the existing composer and offers every supported operation.
        Assert.Contains("id=\"chat-operation-select\"", html, StringComparison.Ordinal);
        Assert.Contains("عملیات", html, StringComparison.Ordinal);
        Assert.Contains("خودکار", html, StringComparison.Ordinal);
        Assert.Contains("پرسش و پاسخ", html, StringComparison.Ordinal);
        Assert.Contains("خلاصه‌سازی", html, StringComparison.Ordinal);
        Assert.Contains("تحلیل سند", html, StringComparison.Ordinal);
        Assert.Contains("استخراج نکات کلیدی", html, StringComparison.Ordinal);
        Assert.Contains("value=\"1\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"4\"", html, StringComparison.Ordinal);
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

        Assert.Contains("هنوز گفتگویی ندارید", html, StringComparison.Ordinal);

        // "گفتگوی جدید" is also the default conversation title, so assert on the button itself.
        Assert.DoesNotContain("chat-new-button", html, StringComparison.Ordinal);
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

        Assert.Contains("chat-notice", html, StringComparison.Ordinal);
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

            // The static renderer emits Persian characters as numeric character references,
            // so decode the markup before asserting on the Persian UI strings.
            return WebUtility.HtmlDecode(output.ToHtmlString());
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
            IReadOnlyList<int>? selectedDocumentIds = null,
            ChatOperation? operation = null,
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

        public Task<DocumentResult<bool>> UploadAsync(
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
