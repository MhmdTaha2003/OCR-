using OCR.Models.Ocr;

namespace OCR.Services.Ocr;

/// <summary>
/// Stores OCR job state and extracted text for client polling.
/// </summary>
public interface IOcrResultStore
{
    void Create(OcrJobResult result);

    OcrJobResult? Get(Guid trackingId);

    void SetStatus(Guid trackingId, OcrJobStatus status);

    void Complete(Guid trackingId, string extractedText, string? recognizedLanguage);

    void Fail(Guid trackingId, string errorMessage);
}
