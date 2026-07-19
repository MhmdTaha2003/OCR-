namespace OCR.Services.Ocr;

/// <summary>
/// Result of offline WinRT OCR recognition.
/// </summary>
public sealed record OcrProcessResult(string Text, string? RecognizedLanguage);

/// <summary>
/// Performs offline OCR using the native Windows.Media.Ocr engine (oneocr.dll).
/// </summary>
public interface IOcrProcessor
{
    Task<OcrProcessResult> ProcessAsync(byte[] imageBytes, CancellationToken cancellationToken = default);
}
