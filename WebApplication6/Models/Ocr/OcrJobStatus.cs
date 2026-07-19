namespace OCR.Models.Ocr;

/// <summary>
/// Lifecycle state of an OCR job tracked by a unique GUID.
/// </summary>
public enum OcrJobStatus
{
    Queued,
    Processing,
    Completed,
    Failed
}
