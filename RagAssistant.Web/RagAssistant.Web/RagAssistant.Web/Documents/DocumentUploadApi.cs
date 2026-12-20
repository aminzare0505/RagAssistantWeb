using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using RagAssistant.Client.Generated;
using RagAssistant.Web.Account;
using RagAssistant.Web.Authentication;

namespace RagAssistant.Web.Documents;

public enum DocumentUploadOutcome
{
    Success,
    ApplicationFailure,
    HttpFailure,
    InvalidResponse,
}

public sealed record DocumentUploadApiResult(
    DocumentUploadOutcome Outcome,
    int? DocumentId,
    string? Message,
    IReadOnlyList<string> Errors,
    int? StatusCode,
    QuotaExceededDetail? Quota = null);

public interface IDocumentUploadApi
{
    Task<DocumentUploadApiResult> UploadAsync(
        DocumentUpload upload,
        CancellationToken cancellationToken = default);
}

internal sealed class DocumentUploadApi : IDocumentUploadApi
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<DocumentUploadApi> _logger;

    public DocumentUploadApi(CircuitHttpClient httpClient, ILogger<DocumentUploadApi> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(logger);

        _httpClient = httpClient.Client;
        _logger = logger;
    }

    public async Task<DocumentUploadApiResult> UploadAsync(
        DocumentUpload upload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upload);

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(((int)upload.Type).ToString(CultureInfo.InvariantCulture)), "Type");
        form.Add(new StringContent(upload.FileName.Trim()), "FileName");

        var collectionName = upload.CollectionName?.Trim();

        if (!string.IsNullOrEmpty(collectionName))
        {
            form.Add(new StringContent(collectionName), "CollectionName");
        }

        form.Add(new StringContent(upload.SizeInBytes.ToString(CultureInfo.InvariantCulture)), "SizeInBytes");
        form.Add(new StringContent(((int)upload.Visibility).ToString(CultureInfo.InvariantCulture)), "Visibility");

        var fileContent = new StreamContent(new NonDisposingStream(upload.Content));
        fileContent.Headers.ContentType = TryParseMediaType(upload.ContentType);
        form.Add(fileContent, "File", upload.FileName.Trim());

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/documents")
        {
            Content = form,
        };

        using var response = await _httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return ParseSuccessBody(body);
        }

        _logger.LogInformation(
            "Document upload failed with HTTP {StatusCode}.",
            (int)response.StatusCode);

        return ParseFailureBody(response.StatusCode, body);
    }

    private static MediaTypeHeaderValue TryParseMediaType(string? contentType)
    {
        if (!string.IsNullOrWhiteSpace(contentType)
            && MediaTypeHeaderValue.TryParse(contentType, out var parsed))
        {
            return parsed;
        }

        return new MediaTypeHeaderValue("application/octet-stream");
    }

    private static DocumentUploadApiResult ParseSuccessBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return InvalidResponse();
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return InvalidResponse();
            }

            var isSuccess = GetBool(root, "isSuccess");
            var message = GetString(root, "message");
            var errors = GetErrors(root);
            var id = GetInt(root, "id");
            var quota = QuotaExceededParser.ParseElement(root);

            if (isSuccess == true)
            {
                return id is > 0
                    ? new DocumentUploadApiResult(
                        DocumentUploadOutcome.Success,
                        id,
                        message,
                        errors,
                        (int)HttpStatusCode.OK)
                    : new DocumentUploadApiResult(
                        DocumentUploadOutcome.InvalidResponse,
                        null,
                        message,
                        errors,
                        (int)HttpStatusCode.OK);
            }

            return new DocumentUploadApiResult(
                DocumentUploadOutcome.ApplicationFailure,
                id,
                message,
                errors,
                (int)HttpStatusCode.OK,
                quota);
        }
        catch (JsonException)
        {
            return InvalidResponse();
        }
    }

    private static DocumentUploadApiResult ParseFailureBody(HttpStatusCode statusCode, string body)
    {
        string? message = null;
        IReadOnlyList<string> errors = [];
        QuotaExceededDetail? quota = null;

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    message = GetString(root, "message")
                              ?? GetString(root, "detail")
                              ?? GetString(root, "title");
                    errors = GetErrors(root);
                    quota = QuotaExceededParser.ParseElement(root);
                }
            }
            catch (JsonException)
            {
                message = null;
            }
        }

        return new DocumentUploadApiResult(
            DocumentUploadOutcome.HttpFailure,
            null,
            message,
            errors,
            (int)statusCode,
            quota);
    }

    private static DocumentUploadApiResult InvalidResponse()
        => new(DocumentUploadOutcome.InvalidResponse, null, null, [], (int)HttpStatusCode.OK);

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement element, string name)
        => TryGetProperty(element, name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool? GetBool(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    private static int? GetInt(JsonElement element, string name)
    {
        if (!TryGetProperty(element, name, out var value) || value.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        return value.TryGetInt32(out var number) ? number : null;
    }

    private static IReadOnlyList<string> GetErrors(JsonElement element)
    {
        if (!TryGetProperty(element, "errors", out var errors))
        {
            return [];
        }

        var result = new List<string>();

        if (errors.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in errors.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                {
                    result.Add(item.GetString()!.Trim());
                }
            }
        }
        else if (errors.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in errors.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in property.Value.EnumerateArray())
                    {
                        if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                        {
                            result.Add(item.GetString()!.Trim());
                        }
                    }
                }
                else if (property.Value.ValueKind == JsonValueKind.String
                         && !string.IsNullOrWhiteSpace(property.Value.GetString()))
                {
                    result.Add(property.Value.GetString()!.Trim());
                }
            }
        }

        return result;
    }

    private sealed class NonDisposingStream : Stream
    {
        private readonly Stream _inner;

        public NonDisposingStream(Stream inner)
        {
            _inner = inner;
        }

        public override bool CanRead => _inner.CanRead;

        public override bool CanSeek => _inner.CanSeek;

        public override bool CanWrite => _inner.CanWrite;

        public override long Length => _inner.Length;

        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        public override void Flush() => _inner.Flush();

        public override Task FlushAsync(CancellationToken cancellationToken)
            => _inner.FlushAsync(cancellationToken);

        public override int Read(byte[] buffer, int offset, int count)
            => _inner.Read(buffer, offset, count);

        public override int Read(Span<byte> buffer)
            => _inner.Read(buffer);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => _inner.ReadAsync(buffer, cancellationToken);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => _inner.ReadAsync(buffer, offset, count, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin)
            => _inner.Seek(offset, origin);

        public override void SetLength(long value) => _inner.SetLength(value);

        public override void Write(byte[] buffer, int offset, int count)
            => _inner.Write(buffer, offset, count);

        public override void Write(ReadOnlySpan<byte> buffer)
            => _inner.Write(buffer);

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            => _inner.WriteAsync(buffer, cancellationToken);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => _inner.WriteAsync(buffer, offset, count, cancellationToken);

        public override void Close()
        {
        }

        protected override void Dispose(bool disposing)
        {
        }

        public override ValueTask DisposeAsync()
            => ValueTask.CompletedTask;
    }
}

