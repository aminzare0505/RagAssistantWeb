using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Documents;
using RagAssistant.Web.Tests.TestSupport;

namespace RagAssistant.Web.Tests;

public sealed class DocumentServiceTests
{
    private static readonly IReadOnlyDictionary<string, IEnumerable<string>> NoHeaders =
        new Dictionary<string, IEnumerable<string>>();

    [Fact]
    public async Task GetDocuments_returns_the_envelope_value()
    {
        var client = new FakeApiClient
        {
            OnGetDocuments = (search, page, pageSize, _) =>
            {
                Assert.Equal("invoice", search);
                Assert.Equal(2, page);
                Assert.Equal(50, pageSize);

                return Task.FromResult(new DocumentDtoPagedResultApiResponse
                {
                    IsSuccess = true,
                    StatusCode = 200,
                    Value = new DocumentDtoPagedResult
                    {
                        Items = [SampleDocument()],
                        Page = 2,
                        PageSize = 50,
                        TotalCount = 51,
                        TotalPages = 2,
                    },
                });
            },
        };

        var result = await CreateService(client).GetDocumentsAsync("invoice", 2, 50);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value!.Items!);
        Assert.Equal(51, result.Value.TotalCount);
    }

    [Fact]
    public async Task GetDocuments_maps_a_400_envelope_to_a_validation_failure()
    {
        var client = new FakeApiClient
        {
            OnGetDocuments = (_, _, _, _) => Task.FromResult(new DocumentDtoPagedResultApiResponse
            {
                IsSuccess = false,
                StatusCode = 400,
                Message = "Page size must be between 1 and 100.",
                Errors = ["Page size must be between 1 and 100."],
            }),
        };

        var result = await CreateService(client).GetDocumentsAsync(null, 1, 500);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Page size must be between 1 and 100.", result.Message);
        Assert.Single(result.Errors);
    }

    [Fact]
    public async Task GetDocument_maps_a_401_to_the_session_expired_message()
    {
        var client = new FakeApiClient
        {
            OnGetDocument = (_, _) => throw new ApiException(
                "Unauthorized",
                (int)HttpStatusCode.Unauthorized,
                "{}",
                NoHeaders,
                null),
        };

        var result = await CreateService(client).GetDocumentAsync(7);

        Assert.False(result.IsSuccess);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal(DocumentMessages.SessionExpired, result.Message);
    }

    [Fact]
    public async Task GetDocument_maps_a_403_to_the_forbidden_message()
    {
        var client = new FakeApiClient
        {
            OnGetDocument = (_, _) => throw new ApiException(
                "Forbidden",
                (int)HttpStatusCode.Forbidden,
                "{}",
                NoHeaders,
                null),
        };

        var result = await CreateService(client).GetDocumentAsync(7);

        Assert.False(result.IsSuccess);
        Assert.Equal(403, result.StatusCode);
        Assert.Equal(DocumentMessages.Forbidden, result.Message);
    }

    [Fact]
    public async Task Delete_maps_a_409_envelope_to_the_conflict_message()
    {
        var client = new FakeApiClient
        {
            OnDelete = (_, _) => throw new ApiException<BooleanApiResponse>(
                "Conflict",
                (int)HttpStatusCode.Conflict,
                "{}",
                NoHeaders,
                new BooleanApiResponse
                {
                    IsSuccess = false,
                    StatusCode = 409,
                    Message = "Document is referenced by chat message sources and cannot be deleted.",
                },
                null),
        };

        var result = await CreateService(client).DeleteAsync(3);

        Assert.False(result.IsSuccess);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal(
            "Document is referenced by chat message sources and cannot be deleted.",
            result.Message);
    }

    [Fact]
    public async Task Upload_forwards_the_metadata_and_stream_to_the_generated_client()
    {
        using var content = new MemoryStream([1, 2, 3]);
        FileType? capturedType = null;
        string? capturedName = null;
        string? capturedCollection = null;
        long? capturedSize = null;
        Stream? capturedStream = null;

        var client = new FakeApiClient
        {
            OnUpload = (type, fileName, collectionName, sizeInBytes, file, _) =>
            {
                capturedType = type;
                capturedName = fileName;
                capturedCollection = collectionName;
                capturedSize = sizeInBytes;
                capturedStream = file.Data;

                return Task.FromResult(new DocumentDtoApiResponse
                {
                    IsSuccess = true,
                    StatusCode = 201,
                    Value = SampleDocument(),
                });
            },
        };

        var result = await CreateService(client).UploadAsync(
            new DocumentUpload((FileType)1, "report.pdf", "contracts", 3, content));

        Assert.True(result.IsSuccess);
        Assert.Equal((FileType)1, capturedType);
        Assert.Equal("report.pdf", capturedName);
        Assert.Equal("contracts", capturedCollection);
        Assert.Equal(3, capturedSize);
        Assert.Same(content, capturedStream);
    }

    [Fact]
    public async Task A_transport_failure_is_mapped_to_the_network_message()
    {
        var client = new FakeApiClient
        {
            OnGetDocuments = (_, _, _, _) => throw new HttpRequestException("connection refused"),
        };

        var result = await CreateService(client).GetDocumentsAsync(null, 1, 20);

        Assert.False(result.IsSuccess);
        Assert.Equal(DocumentMessages.NetworkError, result.Message);
    }

    [Fact]
    public async Task A_timeout_is_mapped_to_the_timeout_message()
    {
        var client = new FakeApiClient
        {
            OnGetDocuments = (_, _, _, _) => throw new TaskCanceledException(),
        };

        var result = await CreateService(client).GetDocumentsAsync(null, 1, 20);

        Assert.False(result.IsSuccess);
        Assert.Equal(DocumentMessages.Timeout, result.Message);
    }

    private static DocumentService CreateService(IClient client)
        => new(client, NullLogger<DocumentService>.Instance);

    private static DocumentDto SampleDocument() => new()
    {
        Id = 1,
        Type = (FileType)1,
        Status = (FileStatus)1,
        FileName = "report.pdf",
        CollectionName = "contracts",
        SizeInBytes = 1024,
        CreationDate = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero),
    };
}
