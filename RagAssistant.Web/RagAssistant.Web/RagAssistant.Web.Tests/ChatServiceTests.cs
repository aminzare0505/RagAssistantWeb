using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using RagAssistant.Client.Generated;
using RagAssistant.Client.Streaming;
using RagAssistant.Web.Chat;
using RagAssistant.Web.Tests.TestSupport;

namespace RagAssistant.Web.Tests;

public sealed class ChatServiceTests
{
    private static readonly IReadOnlyDictionary<string, IEnumerable<string>> NoHeaders =
        new Dictionary<string, IEnumerable<string>>();

    [Fact]
    public async Task GetConversations_returns_the_envelope_value()
    {
        var client = new FakeApiClient
        {
            OnGetUserChats = (page, pageSize, _) =>
            {
                Assert.Equal(2, page);
                Assert.Equal(50, pageSize);

                return Task.FromResult(new ChatConversationDtoPagedResultApiResponse
                {
                    IsSuccess = true,
                    StatusCode = 200,
                    Value = new ChatConversationDtoPagedResult
                    {
                        Items = [SampleConversation(5, "First chat")],
                        Page = 2,
                        PageSize = 50,
                        TotalCount = 51,
                        TotalPages = 2,
                    },
                });
            },
        };

        var result = await CreateService(client).GetConversationsAsync(2, 50);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value!.Items!);
        Assert.Equal(51, result.Value.TotalCount);
    }

    [Fact]
    public async Task GetConversations_maps_a_400_envelope_to_a_validation_failure()
    {
        var client = new FakeApiClient
        {
            OnGetUserChats = (_, _, _) => Task.FromResult(new ChatConversationDtoPagedResultApiResponse
            {
                IsSuccess = false,
                StatusCode = 400,
                Message = "Page size must be between 1 and 100.",
                Errors = ["Page size must be between 1 and 100."],
            }),
        };

        var result = await CreateService(client).GetConversationsAsync(1, 500);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal("Page size must be between 1 and 100.", result.Message);
        Assert.Single(result.Errors);
    }

    [Fact]
    public async Task GetConversation_maps_a_404_envelope_to_the_not_found_message()
    {
        var client = new FakeApiClient
        {
            OnGetChatDetails = (_, _, _, _) => Task.FromResult(new ChatDetailsDtoApiResponse
            {
                IsSuccess = false,
                StatusCode = 404,
                Message = "Conversation not found.",
            }),
        };

        var result = await CreateService(client).GetConversationAsync(9, 1, 100);

        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
        Assert.Equal("Conversation not found.", result.Message);
    }

    [Fact]
    public async Task GetConversation_maps_a_401_to_the_session_expired_message()
    {
        var client = new FakeApiClient
        {
            OnGetChatDetails = (_, _, _, _) => throw new ApiException(
                "Unauthorized",
                (int)HttpStatusCode.Unauthorized,
                "{}",
                NoHeaders,
                null),
        };

        var result = await CreateService(client).GetConversationAsync(9, 1, 100);

        Assert.False(result.IsSuccess);
        Assert.Equal(401, result.StatusCode);
        Assert.Equal(ChatMessages.SessionExpired, result.Message);
    }

    [Fact]
    public async Task GetConversation_maps_a_403_to_the_forbidden_message()
    {
        var client = new FakeApiClient
        {
            OnGetChatDetails = (_, _, _, _) => throw new ApiException(
                "Forbidden",
                (int)HttpStatusCode.Forbidden,
                "{}",
                NoHeaders,
                null),
        };

        var result = await CreateService(client).GetConversationAsync(9, 1, 100);

        Assert.False(result.IsSuccess);
        Assert.Equal(403, result.StatusCode);
        Assert.Equal(ChatMessages.Forbidden, result.Message);
    }

    [Fact]
    public async Task A_transport_failure_is_mapped_to_the_network_message()
    {
        var client = new FakeApiClient
        {
            OnGetUserChats = (_, _, _) => throw new HttpRequestException("connection refused"),
        };

        var result = await CreateService(client).GetConversationsAsync(1, 20);

        Assert.False(result.IsSuccess);
        Assert.Equal(ChatMessages.NetworkError, result.Message);
    }

    [Fact]
    public async Task A_timeout_is_mapped_to_the_timeout_message()
    {
        var client = new FakeApiClient
        {
            OnGetUserChats = (_, _, _) => throw new TaskCanceledException(),
        };

        var result = await CreateService(client).GetConversationsAsync(1, 20);

        Assert.False(result.IsSuccess);
        Assert.Equal(ChatMessages.Timeout, result.Message);
    }

    [Fact]
    public async Task StreamAnswer_yields_every_chunk_in_order()
    {
        var streaming = new FakeStreamingClient(["Hel", "lo", " world"]);

        var chunks = new List<string>();

        await foreach (var chunk in CreateService(new FakeApiClient(), streaming)
                           .StreamAnswerAsync(History(), null, "Title"))
        {
            chunks.Add(chunk);
        }

        Assert.Equal(["Hel", "lo", " world"], chunks);
        Assert.Equal("Title", streaming.CapturedTitle);
        Assert.Null(streaming.CapturedConversationId);
    }

    [Fact]
    public async Task StreamAnswer_forwards_the_selected_documents_and_the_explicit_operation()
    {
        var streaming = new FakeStreamingClient(["ok"]);

        await foreach (var _ in CreateService(new FakeApiClient(), streaming)
                           .StreamAnswerAsync(
                               History(),
                               conversationId: 12,
                               title: null,
                               selectedDocumentIds: [3, 4],
                               operation: ChatOperation._2))
        {
        }

        Assert.Equal([3, 4], streaming.CapturedDocumentIds);
        Assert.Equal(ChatOperation._2, streaming.CapturedOperation);
        Assert.Equal(12, streaming.CapturedConversationId);
    }

    [Fact]
    public async Task StreamAnswer_keeps_the_general_chat_request_when_nothing_is_selected()
    {
        var streaming = new FakeStreamingClient(["ok"]);

        await foreach (var _ in CreateService(new FakeApiClient(), streaming)
                           .StreamAnswerAsync(History(), null, "Title"))
        {
        }

        Assert.Empty(streaming.CapturedDocumentIds);
        Assert.Null(streaming.CapturedOperation);
    }

    [Fact]
    public async Task StreamAnswer_maps_a_streaming_failure_to_a_chat_service_exception()
    {
        var streaming = new FakeStreamingClient
        {
            Failure = new ChatStreamingException("The server reported an error.", statusCode: 403),
        };

        var exception = await Assert.ThrowsAsync<ChatServiceException>(async () =>
        {
            await foreach (var _ in CreateService(new FakeApiClient(), streaming)
                               .StreamAnswerAsync(History(), 3, null))
            {
            }
        });

        Assert.Equal(403, exception.StatusCode);
        Assert.Equal(ChatMessages.Forbidden, exception.Message);
    }

    [Fact]
    public async Task StreamAnswer_maps_an_unimplemented_operation_to_a_localized_message()
    {
        var streaming = new FakeStreamingClient
        {
            Failure = new ChatStreamingException(
                "The 'DocumentAnalysis' operation is not available yet.",
                statusCode: 501),
        };

        var exception = await Assert.ThrowsAsync<ChatServiceException>(async () =>
        {
            await foreach (var _ in CreateService(new FakeApiClient(), streaming)
                               .StreamAnswerAsync(History(), null, null, [7], ChatOperation._3))
            {
            }
        });

        Assert.Equal(501, exception.StatusCode);
        Assert.Equal(ChatMessages.OperationUnavailable, exception.Message);
    }

    [Fact]
    public async Task StreamAnswer_propagates_caller_cancellation()
    {
        using var cts = new CancellationTokenSource();
        var streaming = new FakeStreamingClient(["a"])
        {
            OnChunk = () => cts.Cancel(),
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in CreateService(new FakeApiClient(), streaming)
                               .StreamAnswerAsync(History(), null, "T", cancellationToken: cts.Token))
            {
            }
        });
    }

    private static ChatService CreateService(IClient client, IChatStreamingClient? streaming = null)
        => new(client, streaming ?? new FakeStreamingClient([]), NullLogger<ChatService>.Instance);

    private static IReadOnlyList<Conversation> History() =>
    [
        new Conversation { MessageType = (MessageEnum)ChatRole.User, Text = "hi" },
    ];

    private static ChatConversationDto SampleConversation(long id, string title) => new()
    {
        Id = id,
        UserId = 1,
        Title = title,
        CreatedAt = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero),
        UpdatedAt = new DateTimeOffset(2026, 12, 8, 10, 5, 0, TimeSpan.Zero),
    };

    private sealed class FakeStreamingClient : IChatStreamingClient
    {
        private readonly IReadOnlyList<string> _chunks;

        public FakeStreamingClient(IReadOnlyList<string> chunks) => _chunks = chunks;

        public FakeStreamingClient() => _chunks = [];

        public Exception? Failure { get; init; }

        public Action? OnChunk { get; init; }

        public string? CapturedTitle { get; private set; }

        public long? CapturedConversationId { get; private set; }

        public IReadOnlyList<int> CapturedDocumentIds { get; private set; } = [];

        public ChatOperation? CapturedOperation { get; private set; }

        public async IAsyncEnumerable<string> StreamTextAsync(
            IReadOnlyList<Conversation> history,
            long? conversationId,
            string? title,
            IReadOnlyList<int>? selectedDocumentIds = null,
            ChatOperation? operation = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            CapturedTitle = title;
            CapturedConversationId = conversationId;
            CapturedDocumentIds = selectedDocumentIds ?? [];
            CapturedOperation = operation;

            foreach (var chunk in _chunks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                OnChunk?.Invoke();
                yield return chunk;
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (Failure is not null)
            {
                throw Failure;
            }

            await Task.CompletedTask;
        }
    }
}
