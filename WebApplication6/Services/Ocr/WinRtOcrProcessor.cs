using System.Runtime.InteropServices.WindowsRuntime;
using System.Runtime.Versioning;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace OCR.Services.Ocr;

/// <summary>
/// Uses <see cref="OcrEngine"/> (Windows Snipping Tool stack) on a thread-pool thread
/// to avoid STA/MTA deadlocks with WinRT async COM calls.
/// </summary>
[SupportedOSPlatform("windows10.0.19041.0")]
public sealed class WinRtOcrProcessor : IOcrProcessor
{
    private readonly Lazy<OcrEngine> _engine;
    private readonly ILogger<WinRtOcrProcessor> _logger;

    public WinRtOcrProcessor(ILogger<WinRtOcrProcessor> logger)
    {
        _logger = logger;
        _engine = new Lazy<OcrEngine>(CreateOcrEngine);
    }

    public Task<OcrProcessResult> ProcessAsync(byte[] imageBytes, CancellationToken cancellationToken = default)
    {
        // Marshal WinRT work off the ASP.NET request/worker thread to reduce COM apartment issues.
        return Task.Run(async () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(imageBytes.AsBuffer()).AsTask().ConfigureAwait(false);
            stream.Seek(0);

            var decoder = await BitmapDecoder.CreateAsync(stream).AsTask().ConfigureAwait(false);
            var softwareBitmap = await decoder
                .GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied)
                .AsTask()
                .ConfigureAwait(false);

            var engine = _engine.Value;
            var ocrResult = await engine.RecognizeAsync(softwareBitmap).AsTask().ConfigureAwait(false);

            var text = ocrResult?.Text ?? string.Empty;
            var language = engine.RecognizerLanguage?.LanguageTag;

            _logger.LogInformation(
                "OCR completed using language {Language}, extracted {CharacterCount} characters.",
                language,
                text.Length);

            return new OcrProcessResult(text, language);
        }, cancellationToken);
    }

    /// <summary>
    /// Prefers Arabic when installed, then English, then the user's profile languages.
    /// </summary>
    private OcrEngine CreateOcrEngine()
    {
        var arabic = new Language("ar");
        var english = new Language("en");

        if (OcrEngine.IsLanguageSupported(arabic))
        {
            _logger.LogInformation("Initializing OcrEngine with Arabic (ar) language pack.");
            return OcrEngine.TryCreateFromLanguage(arabic)
                ?? throw new InvalidOperationException("Arabic OCR language pack is reported as supported but could not be loaded.");
        }

        if (OcrEngine.IsLanguageSupported(english))
        {
            _logger.LogInformation("Initializing OcrEngine with English (en) language pack.");
            return OcrEngine.TryCreateFromLanguage(english)
                ?? throw new InvalidOperationException("English OCR language pack is reported as supported but could not be loaded.");
        }

        _logger.LogWarning("Arabic and English OCR packs unavailable; falling back to user profile languages.");
        return OcrEngine.TryCreateFromUserProfileLanguages()
            ?? throw new InvalidOperationException(
                "No OCR language pack is available. Install Arabic or English OCR via Windows Settings > Time & language > Language & region.");
    }
}
