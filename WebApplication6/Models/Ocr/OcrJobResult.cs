namespace OCR.Models.Ocr;

/// <summary>
/// Cached OCR outcome keyed by tracking GUID for polling clients.
/// </summary>
public sealed class OcrJobResult
{
    public required Guid TrackingId { get; init; }

    public OcrJobStatus Status { get; set; } = OcrJobStatus.Queued;

    public string? ExtractedText { get; set; }

    public string? ErrorMessage { get; set; }

    public string? RecognizedLanguage { get; set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt { get; set; }
}