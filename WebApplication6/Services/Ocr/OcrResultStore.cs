using Microsoft.Extensions.Caching.Memory;
using OCR.Models.Ocr;

namespace OCR.Services.Ocr;

/// <summary>
/// <see cref="IMemoryCache"/>-backed store for OCR job results with a 30-minute retention window.
/// </summary>
public sealed class OcrResultStore : IOcrResultStore
{
    private const string CacheKeyPrefix = "ocr-job:";
    private static readonly TimeSpan ResultLifetime = TimeSpan.FromMinutes(30);

    private readonly IMemoryCache _cache;

    public OcrResultStore(IMemoryCache cache)
    {
        _cache = cache;
    }

    public void Create(OcrJobResult result)
    {
        _cache.Set(GetCacheKey(result.TrackingId), result, ResultLifetime);
    }

    public OcrJobResult? Get(Guid trackingId)
    {
        return _cache.TryGetValue(GetCacheKey(trackingId), out OcrJobResult? result)
            ? result
            : null;
    }

    public void SetStatus(Guid trackingId, OcrJobStatus status)
    {
        if (_cache.TryGetValue(GetCacheKey(trackingId), out OcrJobResult? result) && result is not null)
        {
            result.Status = status;
            _cache.Set(GetCacheKey(trackingId), result, ResultLifetime);
        }
    }

    public void Complete(Guid trackingId, string extractedText, string? recognizedLanguage)
    {
        if (_cache.TryGetValue(GetCacheKey(trackingId), out OcrJobResult? result) && result is not null)
        {
            result.Status = OcrJobStatus.Completed;
            result.ExtractedText = extractedText;
            result.RecognizedLanguage = recognizedLanguage;
            result.CompletedAt = DateTimeOffset.UtcNow;
            _cache.Set(GetCacheKey(trackingId), result, ResultLifetime);
        }
    }

    public void Fail(Guid trackingId, string errorMessage)
    {
        if (_cache.TryGetValue(GetCacheKey(trackingId), out OcrJobResult? result) && result is not null)
        {
            result.Status = OcrJobStatus.Failed;
            result.ErrorMessage = errorMessage;
            result.CompletedAt = DateTimeOffset.UtcNow;
            _cache.Set(GetCacheKey(trackingId), result, ResultLifetime);
        }
    }

    private static string GetCacheKey(Guid trackingId) => $"{CacheKeyPrefix}{trackingId:N}";
}
