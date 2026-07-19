using Microsoft.AspNetCore.Mvc;
using OCR.Models.Ocr;
using OCR.Services.Ocr;

namespace OCR.Controllers;

/// <summary>
/// Accepts image uploads, enqueues OCR jobs, and exposes polling endpoints.
/// </summary>
public class OcrController : Controller
{
    private const long MaxUploadBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/jpg",
        "image/bmp",
        "image/tiff",
        "image/gif"
    };

    private readonly IOcrJobQueue _jobQueue;
    private readonly IOcrResultStore _resultStore;
    private readonly ILogger<OcrController> _logger;

    public OcrController(
        IOcrJobQueue jobQueue,
        IOcrResultStore resultStore,
        ILogger<OcrController> logger)
    {
        _jobQueue = jobQueue;
        _resultStore = resultStore;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? image, CancellationToken cancellationToken)
    {
        if (image is null || image.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Please select an image file to upload.");
            return View("Index");
        }

        if (image.Length > MaxUploadBytes)
        {
            ModelState.AddModelError(string.Empty, "Image must be 10 MB or smaller.");
            return View("Index");
        }

        if (!AllowedContentTypes.Contains(image.ContentType))
        {
            ModelState.AddModelError(string.Empty, "Unsupported image type. Use PNG, JPEG, BMP, TIFF, or GIF.");
            return View("Index");
        }

        await using var memoryStream = new MemoryStream();
        await image.CopyToAsync(memoryStream, cancellationToken).ConfigureAwait(false);
        var imageBytes = memoryStream.ToArray();

        var trackingId = Guid.NewGuid();
        var job = new OcrJobResult
        {
            TrackingId = trackingId,
            Status = OcrJobStatus.Queued
        };

        _resultStore.Create(job);

        var workItem = new OcrWorkItem
        {
            TrackingId = trackingId,
            ImageBytes = imageBytes,
            ContentType = image.ContentType
        };

        await _jobQueue.EnqueueAsync(workItem, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Enqueued OCR job {TrackingId} ({ByteCount} bytes).", trackingId, imageBytes.Length);

        return RedirectToAction(nameof(Poll), new { id = trackingId });
    }

    [HttpGet]
    public IActionResult Poll(Guid id)
    {
        var job = _resultStore.Get(id);
        if (job is null)
        {
            return NotFound();
        }

        return View(job);
    }

    [HttpGet]
    public IActionResult Status(Guid id)
    {
        var job = _resultStore.Get(id);
        if (job is null)
        {
            return NotFound(new { message = "Tracking ID not found or expired." });
        }

        return Json(new
        {
            trackingId = job.TrackingId,
            status = job.Status.ToString(),
            text = job.ExtractedText,
            error = job.ErrorMessage,
            language = job.RecognizedLanguage,
            isComplete = job.Status is OcrJobStatus.Completed or OcrJobStatus.Failed
        });
    }
}
