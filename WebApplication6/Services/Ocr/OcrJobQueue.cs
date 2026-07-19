using System.Threading.Channels;
using OCR.Models.Ocr;

namespace OCR.Services.Ocr;

/// <summary>
/// Unbounded <see cref="Channel{T}"/> wrapper with a single reader for serialized OCR execution.
/// </summary>
public sealed class OcrJobQueue : IOcrJobQueue
{
    private readonly Channel<OcrWorkItem> _channel = Channel.CreateUnbounded<OcrWorkItem>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });

    public ValueTask EnqueueAsync(OcrWorkItem workItem, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(workItem, cancellationToken);

    public IAsyncEnumerable<OcrWorkItem> ReadAllAsync(CancellationToken cancellationToken = default) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
