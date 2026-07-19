namespace OCR.Models.Ocr;

/// <summary>
/// Payload enqueued for background OCR processing.
/// </summary>
public sealed class OcrWorkItem
{
    public required Guid TrackingId { get; init; }
    public required byte[] ImageBytes { get; init; }
    public required string ContentType { get; init; }
}