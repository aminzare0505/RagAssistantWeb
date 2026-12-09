using System.Net;
using System.Threading.Channels;

namespace RagAssistant.Web.Tests.TestSupport;

/// <summary>
/// A readable <see cref="Stream"/> fed chunk by chunk from a test, so a streaming response can be
/// released incrementally instead of being buffered before the consumer sees it.
/// </summary>
internal sealed class ChunkedReadStream : Stream
{
    private readonly Channel<byte[]> _channel = Channel.CreateUnbounded<byte[]>();
    private byte[] _current = [];
    private int _offset;

    public void Write(string text) => _channel.Writer.TryWrite(System.Text.Encoding.UTF8.GetBytes(text));

    public void Complete() => _channel.Writer.TryComplete();

    public override async ValueTask<int> ReadAsync(
        Memory<byte> buffer,
        CancellationToken cancellationToken = default)
    {
        while (_offset >= _current.Length)
        {
            if (!await _channel.Reader.WaitToReadAsync(cancellationToken))
            {
                return 0;
            }

            if (_channel.Reader.TryRead(out var chunk))
            {
                _current = chunk;
                _offset = 0;
            }
        }

        var count = Math.Min(buffer.Length, _current.Length - _offset);
        _current.AsMemory(_offset, count).CopyTo(buffer);
        _offset += count;
        return count;
    }

    public override Task<int> ReadAsync(
        byte[] buffer,
        int offset,
        int count,
        CancellationToken cancellationToken)
        => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count)
        => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>
/// <see cref="HttpContent"/> that exposes a caller-owned stream directly, bypassing buffering.
/// </summary>
internal sealed class StreamingHttpContent : HttpContent
{
    private readonly Stream _stream;

    public StreamingHttpContent(Stream stream) => _stream = stream;

    protected override Task SerializeToStreamAsync(Stream target, TransportContext? context)
        => _stream.CopyToAsync(target);

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }

    protected override Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
        => Task.FromResult(_stream);
}

/// <summary>
/// Handler that returns a streaming response so the SSE client can be exercised without a server.
/// </summary>
internal sealed class StreamingStubHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public StreamingStubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        => _responder = responder;

    public HttpRequestMessage? LastRequest { get; private set; }

    public string? LastBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        return _responder(request);
    }
}
