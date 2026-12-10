using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Components.Pages;
using RagAssistant.Web.Documents;

namespace RagAssistant.Web.Tests;

/// <summary>
/// Renders the documents page with the framework's static renderer and fake services, so the
/// markup and the permission-aware actions are verified without a browser or a live API.
/// </summary>
public sealed class DocumentsPageTests
{
    [Fact]
    public async Task The_page_renders_the_toolbar_and_the_empty_state()
    {
        var html = await RenderAsync(EmptyPage(), AllPermissions());

        Assert.Contains("dir=\"rtl\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"documents-search\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"documents-page-size\"", html, StringComparison.Ordinal);
        Assert.Contains("هنوز سندی ندارید", html, StringComparison.Ordinal);
        Assert.Contains("بارگذاری سند", html, StringComparison.Ordinal);
        Assert.DoesNotContain("documents-notice is-error", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Upload_is_hidden_when_the_token_withholds_the_create_permission()
    {
        var html = await RenderAsync(EmptyPage(), new AuthenticationUser
        {
            UserId = "1",
            UserName = "reader",
            Permissions = [DocumentPermissions.Read],
        });

        Assert.Contains("هنوز سندی ندارید", html, StringComparison.Ordinal);
        Assert.DoesNotContain("بارگذاری سند", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_document_row_renders_its_name_status_and_actions()
    {
        var page = new DocumentDtoPagedResult
        {
            Items =
            [
                new DocumentDto
                {
                    Id = 4,
                    Type = (FileType)1,
                    Status = (FileStatus)4,
                    FileName = "report.pdf",
                    CollectionName = "contracts",
                    SizeInBytes = 2048,
                    CreationDate = new DateTimeOffset(2026, 12, 8, 9, 30, 0, TimeSpan.Zero),
                },
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 1,
            TotalPages = 1,
        };

        var html = await RenderAsync(page, AllPermissions());

        Assert.Contains("report.pdf", html, StringComparison.Ordinal);
        Assert.Contains("contracts", html, StringComparison.Ordinal);
        Assert.Contains("PDF", html, StringComparison.Ordinal);
        Assert.Contains("2 KB", html, StringComparison.Ordinal);
        Assert.Contains("در حال پردازش", html, StringComparison.Ordinal);
        Assert.Contains("جزئیات", html, StringComparison.Ordinal);
        Assert.Contains("ویرایش", html, StringComparison.Ordinal);
        Assert.Contains("حذف", html, StringComparison.Ordinal);
        Assert.Contains("صفحه 1 از 1", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_document_row_keeps_the_status_returned_by_the_api()
    {
        var page = new DocumentDtoPagedResult
        {
            Items =
            [
                new DocumentDto
                {
                    Id = 9,
                    Type = (FileType)5,
                    Status = (FileStatus)2,
                    FileName = null,
                    SizeInBytes = null,
                    CreationDate = null,
                },
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 1,
            TotalPages = 1,
        };

        var html = await RenderAsync(page, AllPermissions());

        Assert.Contains("ایندکس‌شده", html, StringComparison.Ordinal);
        Assert.Contains("سند #9", html, StringComparison.Ordinal);
        Assert.Contains("بدون مجموعه", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_load_failure_renders_an_alert_with_the_message()
    {
        var service = new FakeDocumentService
        {
            GetDocumentsResult = DocumentResult<DocumentDtoPagedResult>.Failure(
                DocumentMessages.NetworkError),
        };

        var html = await RenderAsync(service, AllPermissions());

        Assert.Contains("documents-notice is-error", html, StringComparison.Ordinal);
        Assert.Contains(DocumentMessages.NetworkError, html, StringComparison.Ordinal);
    }

    private static FakeDocumentService EmptyPage() => new()
    {
        GetDocumentsResult = DocumentResult<DocumentDtoPagedResult>.Success(new DocumentDtoPagedResult
        {
            Items = [],
            Page = 1,
            PageSize = 20,
            TotalCount = 0,
            TotalPages = 0,
        }),
    };

    private static AuthenticationUser AllPermissions() => new()
    {
        UserId = "1",
        UserName = "admin",
        Permissions =
        [
            DocumentPermissions.Read,
            DocumentPermissions.Create,
            DocumentPermissions.Update,
            DocumentPermissions.Delete,
        ],
    };

    private static async Task<string> RenderAsync(FakeDocumentService service, AuthenticationUser user)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddScoped<IDocumentService>(_ => service);
        services.AddScoped<IAuthenticationService>(_ => new FakeAuthenticationService(user));

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);

        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<RagAssistant.Web.Components.Pages.Documents>();

            // The static renderer emits Persian characters as numeric character references,
            // so decode the markup before asserting on the Persian UI strings.
            return WebUtility.HtmlDecode(output.ToHtmlString());
        });
    }

    private static async Task<string> RenderAsync(DocumentDtoPagedResult page, AuthenticationUser user)
        => await RenderAsync(
            new FakeDocumentService
            {
                GetDocumentsResult = DocumentResult<DocumentDtoPagedResult>.Success(page),
            },
            user);

    private sealed class FakeDocumentService : IDocumentService
    {
        public DocumentResult<DocumentDtoPagedResult> GetDocumentsResult { get; set; } =
            DocumentResult<DocumentDtoPagedResult>.Failure("not configured");

        public Task<DocumentResult<DocumentDtoPagedResult>> GetDocumentsAsync(
            string? search,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            => Task.FromResult(GetDocumentsResult);

        public Task<DocumentResult<DocumentDto>> GetDocumentAsync(
            int id,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not open details.");

        public Task<DocumentResult<bool>> UploadAsync(
            DocumentUpload upload,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not upload.");

        public Task<DocumentResult<DocumentDto>> UpdateMetadataAsync(
            int id,
            FileType type,
            string fileName,
            string? collectionName,
            long? sizeInBytes,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not update.");

        public Task<DocumentResult<bool>> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The render test must not delete.");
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
}
