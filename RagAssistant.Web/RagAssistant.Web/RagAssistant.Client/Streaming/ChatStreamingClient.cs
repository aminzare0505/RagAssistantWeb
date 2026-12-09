using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using RagAssistant.Client.Generated;

namespace RagAssistant.Client.Streaming;

/// <summary>
/// Reads the RagAssistant chat Server-Sent Events stream incrementally.
/// </summary>
/// <remarks>
/// The <see cref="HttpClient"/> is supplied by the host so that the existing base address and
/// bearer-token handler are reused. The response body is never buffered: each SSE event is parsed
/// from the network stream and yielded immediately.
/// </remarks>
public sealed class ChatStreamingClient : IChatStreamingClient
{
    private const string StreamPath = "api/Chat/ChatStream";
    private const int MaxErrorBodyLength = 8 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public ChatStreamingClient(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
    }

    public async IAsyncEnumerable<string> StreamTextAsync(
        IReadOnlyList<Conversation> history,
        long? conversationId,
        string? title,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(history);

        using var request = BuildRequest(history, conversationId, title);

        using var response = await _httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var message = await ReadErrorMessageAsync(response, cancellationToken).ConfigureAwait(false);

            throw new ChatStreamingException(
                message ?? $"The chat request failed with HTTP {(int)response.StatusCode}.",
                (int)response.StatusCode);
        }

        await using var stream = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);

        using var reader = new StreamReader(stream, Encoding.UTF8);

        await foreach (var sseEvent in SseEventReader.ReadAsync(reader, cancellationToken).ConfigureAwait(false))
        {
            switch (sseEvent.Kind)
            {
                case SseEventKind.Chunk:
                    yield return sseEvent.Text ?? string.Empty;
                    break;

                case SseEventKind.Completed:
                    yield break;

                case SseEventKind.Error:
                    throw new ChatStreamingException(
                        sseEvent.Text ?? "The server reported an error while generating the response.");
            }
        }
    }

    private static HttpRequestMessage BuildRequest(
        IReadOnlyList<Conversation> history,
        long? conversationId,
        string? title)
    {
        var uri = new StringBuilder(StreamPath);
        var hasQuery = false;

        if (conversationId is not null)
        {
            uri.Append("?conversationId=")
                .Append(Uri.EscapeDataString(conversationId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            hasQuery = true;
        }

        if (!string.IsNullOrWhiteSpace(title))
        {
            uri.Append(hasQuery ? '&' : '?')
                .Append("title=")
                .Append(Uri.EscapeDataString(title));
        }

        var body = JsonSerializer.SerializeToUtf8Bytes(history, JsonOptions);
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, uri.ToString())
        {
            Content = content,
        };

        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        return request;
    }

    private static async Task<string?> ReadErrorMessageAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            if (body.Length > MaxErrorBodyLength)
            {
                body = body[..MaxErrorBodyLength];
            }

            var envelope = JsonSerializer.Deserialize<ConversationListApiResponse>(body, JsonOptions);

            return string.IsNullOrWhiteSpace(envelope?.Message) ? null : envelope.Message.Trim();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }
}
