using System.Globalization;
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
        IReadOnlyList<int>? selectedDocumentIds = null,
        ChatOperation? operation = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(history);

        using var request = BuildRequest(history, conversationId, title, selectedDocumentIds, operation);

        using var response = await _httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            var (message, quota) = await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false);

            throw new ChatStreamingException(
                message ?? $"The chat request failed with HTTP {(int)response.StatusCode}.",
                (int)response.StatusCode,
                quota: quota);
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
        string? title,
        IReadOnlyList<int>? selectedDocumentIds,
        ChatOperation? operation)
    {
        var uri = new StringBuilder(StreamPath);
        var hasQuery = false;

        if (conversationId is not null)
        {
            AppendQuery(uri, ref hasQuery, "conversationId", conversationId.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(title))
        {
            AppendQuery(uri, ref hasQuery, "title", title);
        }

        if (selectedDocumentIds is not null)
        {
            // One parameter per id, which is how the existing int[] query parameter binds.
            foreach (var documentId in selectedDocumentIds.Where(id => id > 0).Distinct())
            {
                AppendQuery(uri, ref hasQuery, "selectedDocumentIds", documentId.ToString(CultureInfo.InvariantCulture));
            }
        }

        if (operation is not null)
        {
            // The generated enum carries the numeric contract values (1..4); sending the number
            // keeps the binding independent of member names and of the current culture.
            AppendQuery(uri, ref hasQuery, "operation", ((int)operation.Value).ToString(CultureInfo.InvariantCulture));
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

    private static void AppendQuery(StringBuilder uri, ref bool hasQuery, string name, string value)
    {
        uri.Append(hasQuery ? '&' : '?')
            .Append(name)
            .Append('=')
            .Append(Uri.EscapeDataString(value));

        hasQuery = true;
    }

    private static async Task<(string? Message, QuotaExceededDetail? Quota)> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(body))
            {
                return (null, null);
            }

            if (body.Length > MaxErrorBodyLength)
            {
                body = body[..MaxErrorBodyLength];
            }

            var envelope = JsonSerializer.Deserialize<ConversationListApiResponse>(body, JsonOptions);

            var message = string.IsNullOrWhiteSpace(envelope?.Message) ? null : envelope.Message.Trim();
            var quota = envelope?.Quota ?? ReadQuotaFromBody(body);

            return (message, quota);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or NotSupportedException)
        {
            return (null, null);
        }
    }

    private static QuotaExceededDetail? ReadQuotaFromBody(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "quota", StringComparison.OrdinalIgnoreCase)
                    && property.Value.ValueKind == JsonValueKind.Object)
                {
                    return property.Value.Deserialize<QuotaExceededDetail>(JsonOptions);
                }
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }
}
