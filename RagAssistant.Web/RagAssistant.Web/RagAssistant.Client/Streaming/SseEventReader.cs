using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace RagAssistant.Client.Streaming;

internal enum SseEventKind
{
    Chunk,
    Completed,
    Error,
}

internal sealed record SseEvent(SseEventKind Kind, string? Text);

/// <summary>
/// Minimal Server-Sent Events reader for the RagAssistant chat protocol.
/// </summary>
/// <remarks>
/// Supports the fields the API uses (<c>event</c> and <c>data</c>), ignores comments and other
/// fields, joins multi-line data with <c>\n</c>, and emits an event at each blank line. Data
/// payloads are JSON-encoded strings; <c>"[DONE]"</c> marks completion and <c>event: error</c>
/// marks a failure.
/// </remarks>
internal static class SseEventReader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async IAsyncEnumerable<SseEvent> ReadAsync(
        StreamReader reader,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var eventType = "message";
        var data = new StringBuilder();

        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);

            if (line is null)
            {
                break;
            }

            if (line.Length == 0)
            {
                if (data.Length > 0)
                {
                    yield return CreateEvent(eventType, data.ToString());
                }

                eventType = "message";
                data.Clear();
                continue;
            }

            if (line[0] == ':')
            {
                // Comment / keep-alive.
                continue;
            }

            var colon = line.IndexOf(':');
            var field = colon < 0 ? line : line[..colon];
            var value = colon < 0 ? string.Empty : line[(colon + 1)..];

            if (value.StartsWith(' '))
            {
                value = value[1..];
            }

            switch (field)
            {
                case "event":
                    eventType = value;
                    break;

                case "data":
                    if (data.Length > 0)
                    {
                        data.Append('\n');
                    }

                    data.Append(value);
                    break;
            }
        }

        // A final event without a trailing blank line (connection closed).
        if (data.Length > 0)
        {
            yield return CreateEvent(eventType, data.ToString());
        }
    }

    private static SseEvent CreateEvent(string eventType, string rawData)
    {
        var payload = TryDecodeString(rawData) ?? rawData;

        if (string.Equals(eventType, "error", StringComparison.OrdinalIgnoreCase))
        {
            return new SseEvent(SseEventKind.Error, payload);
        }

        if (string.Equals(payload, "[DONE]", StringComparison.Ordinal))
        {
            return new SseEvent(SseEventKind.Completed, null);
        }

        return new SseEvent(SseEventKind.Chunk, payload);
    }

    private static string? TryDecodeString(string data)
    {
        try
        {
            return JsonSerializer.Deserialize<string>(data, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
