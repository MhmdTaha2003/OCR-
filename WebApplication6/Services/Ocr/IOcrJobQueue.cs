using OCR.Models.Ocr;

namespace OCR.Services.Ocr;

/// <summary>
/// Thread-safe channel queue for OCR work items consumed by the background worker.
/// </summary>
public interface IOcrJobQueue
{
    ValueTask EnqueueAsync(OcrWorkItem workItem, CancellationToken cancellationToken = default);

    IAsyncEnumerable<OcrWorkItem> ReadAllAsync(CancellationToken cancellationToken = default);
}
