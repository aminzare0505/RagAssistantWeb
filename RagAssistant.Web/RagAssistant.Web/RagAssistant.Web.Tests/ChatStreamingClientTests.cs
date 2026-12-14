using System.Net;
using System.Text.Json;
using RagAssistant.Client.Generated;
using RagAssistant.Client.Streaming;
using RagAssistant.Web.Tests.TestSupport;

namespace RagAssistant.Web.Tests;

public sealed class ChatStreamingClientTests
{
    [Fact]
    public async Task The_first_chunk_is_observed_before_the_response_completes()
    {
        var stream = new ChunkedReadStream();
        var client = CreateClient(stream);

        var received = new List<string>();
        var firstChunkSeen = new TaskCompletionSource();

        var consume = Task.Run(async () =>
        {
            await foreach (var chunk in client.StreamTextAsync(History(), null, "Title"))
            {
                received.Add(chunk);
                firstChunkSeen.TrySetResult();

                if (received.Count == 1)
                {
                    // The stream is still open here; a second chunk proves incremental delivery.
                    stream.Write(Sse("second"));
                    stream.Write("data: \"[DONE]\"\n\n");
                    stream.Complete();
                }
            }
        });

        stream.Write(Sse("first"));
        await firstChunkSeen.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await consume.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(["first", "second"], received);
    }

    [Fact]
    public async Task The_done_marker_ends_the_enumeration()
    {
        var stream = new ChunkedReadStream();
        stream.Write(Sse("only"));
        stream.Write("data: \"[DONE]\"\n\n");
        stream.Write(Sse("ignored"));
        stream.Complete();

        var received = await CollectAsync(CreateClient(stream).StreamTextAsync(History(), null, "T"));

        Assert.Equal(["only"], received);
    }

    [Fact]
    public async Task An_error_event_throws_a_streaming_exception()
    {
        var stream = new ChunkedReadStream();
        stream.Write("event: error\ndata: \"model unavailable\"\n\n");
        stream.Complete();

        var exception = await Assert.ThrowsAsync<ChatStreamingException>(async () =>
            await CollectAsync(CreateClient(stream).StreamTextAsync(History(), null, "T")));

        Assert.Equal("model unavailable", exception.Message);
        Assert.Null(exception.StatusCode);
    }

    [Fact]
    public async Task A_non_success_status_surfaces_the_envelope_message_and_status()
    {
        var handler = new StreamingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new ConversationListApiResponse
                {
                    IsSuccess = false,
                    StatusCode = 403,
                    Message = "Chat is disabled for this account.",
                }),
                System.Text.Encoding.UTF8,
                "application/json"),
        });

        var client = new ChatStreamingClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

        var exception = await Assert.ThrowsAsync<ChatStreamingException>(async () =>
            await CollectAsync(client.StreamTextAsync(History(), null, "T")));

        Assert.Equal(403, exception.StatusCode);
        Assert.Equal("Chat is disabled for this account.", exception.Message);
    }

    [Fact]
    public async Task Cancellation_stops_reading_the_stream()
    {
        var stream = new ChunkedReadStream();
        stream.Write(Sse("first"));
        // Deliberately never complete the stream.

        using var cts = new CancellationTokenSource();
        var client = CreateClient(stream);

        var received = new List<string>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var chunk in client.StreamTextAsync(History(), null, "T", cancellationToken: cts.Token))
            {
                received.Add(chunk);
                cts.Cancel();
            }
        });

        Assert.Equal(["first"], received);
    }

    [Fact]
    public async Task The_request_targets_the_stream_endpoint_with_query_and_json_body()
    {
        var stream = new ChunkedReadStream();
        stream.Write("data: \"[DONE]\"\n\n");
        stream.Complete();

        var handler = new StreamingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamingHttpContent(stream),
        });

        var client = new ChatStreamingClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

        await CollectAsync(client.StreamTextAsync(History(), 42, "My chat"));

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal(
            "https://api.test/api/Chat/ChatStream?conversationId=42&title=My%20chat",
            handler.LastRequest.RequestUri!.AbsoluteUri);
        Assert.Contains("text/event-stream", handler.LastRequest.Headers.Accept.ToString(), StringComparison.Ordinal);
        Assert.Contains("\"messageType\":1", handler.LastBody, StringComparison.Ordinal);
        Assert.Contains("\"text\":\"hi\"", handler.LastBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_selected_documents_and_the_operation_travel_on_the_existing_query_parameters()
    {
        var stream = new ChunkedReadStream();
        stream.Write("data: \"[DONE]\"\n\n");
        stream.Complete();

        var handler = new StreamingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamingHttpContent(stream),
        });

        var client = new ChatStreamingClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

        await CollectAsync(client.StreamTextAsync(
            History(),
            42,
            "My chat",
            selectedDocumentIds: [7, 9],
            operation: ChatOperation._2));

        Assert.NotNull(handler.LastRequest);
        Assert.Equal(
            "https://api.test/api/Chat/ChatStream?conversationId=42&title=My%20chat&selectedDocumentIds=7&selectedDocumentIds=9&operation=2",
            handler.LastRequest!.RequestUri!.AbsoluteUri);

        // The ids stay off the conversation body: the endpoint reads them from the query.
        Assert.Contains("\"documentId\":null", handler.LastBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Duplicate_and_invalid_document_ids_are_not_sent_twice()
    {
        var stream = new ChunkedReadStream();
        stream.Write("data: \"[DONE]\"\n\n");
        stream.Complete();

        var handler = new StreamingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamingHttpContent(stream),
        });

        var client = new ChatStreamingClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

        await CollectAsync(client.StreamTextAsync(History(), null, null, selectedDocumentIds: [5, 0, 5, -2]));

        Assert.Equal(
            "https://api.test/api/Chat/ChatStream?selectedDocumentIds=5",
            handler.LastRequest!.RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task An_empty_selection_and_auto_operation_leave_the_request_unchanged()
    {
        var stream = new ChunkedReadStream();
        stream.Write("data: \"[DONE]\"\n\n");
        stream.Complete();

        var handler = new StreamingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamingHttpContent(stream),
        });

        var client = new ChatStreamingClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });

        await CollectAsync(client.StreamTextAsync(History(), null, null, selectedDocumentIds: [], operation: null));

        Assert.Equal(
            "https://api.test/api/Chat/ChatStream",
            handler.LastRequest!.RequestUri!.AbsoluteUri);
    }

    private static ChatStreamingClient CreateClient(ChunkedReadStream stream)
    {
        var handler = new StreamingStubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamingHttpContent(stream),
        });

        return new ChatStreamingClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });
    }

    private static string Sse(string text) => $"data: {JsonSerializer.Serialize(text)}\n\n";

    private static IReadOnlyList<Conversation> History() =>
    [
        new Conversation { MessageType = (MessageEnum)1, Text = "hi" },
    ];

    private static async Task<List<string>> CollectAsync(IAsyncEnumerable<string> source)
    {
        var items = new List<string>();

        await foreach (var item in source)
        {
            items.Add(item);
        }

        return items;
    }
}
