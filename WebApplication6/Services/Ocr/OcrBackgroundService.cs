using OCR.Models.Ocr;

namespace OCR.Services.Ocr;

/// <summary>
/// Hosted worker that dequeues OCR jobs and stores results for polling clients.
/// </summary>
public sealed class OcrBackgroundService : BackgroundService
{
    private readonly IOcrJobQueue _jobQueue;
    private readonly IOcrResultStore _resultStore;
    private readonly IOcrProcessor _ocrProcessor;
    private readonly ILogger<OcrBackgroundService> _logger;

    public OcrBackgroundService(
        IOcrJobQueue jobQueue,
        IOcrResultStore resultStore,
        IOcrProcessor ocrProcessor,
        ILogger<OcrBackgroundService> logger)
    {
        _jobQueue = jobQueue;
        _resultStore = resultStore;
        _ocrProcessor = ocrProcessor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OCR background worker started.");

        try
        {
            await foreach (var workItem in _jobQueue.ReadAllAsync(stoppingToken).ConfigureAwait(false))
            {
                await ProcessWorkItemAsync(workItem, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("OCR background worker stopping.");
        }
    }

    private async Task ProcessWorkItemAsync(OcrWorkItem workItem, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing OCR job {TrackingId}.", workItem.TrackingId);
        _resultStore.SetStatus(workItem.TrackingId, OcrJobStatus.Processing);

        try
        {
            var result = await _ocrProcessor
                .ProcessAsync(workItem.ImageBytes, cancellationToken)
                .ConfigureAwait(false);

            _resultStore.Complete(workItem.TrackingId, result.Text, result.RecognizedLanguage);
            _logger.LogInformation("OCR job {TrackingId} completed.", workItem.TrackingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OCR job {TrackingId} failed.", workItem.TrackingId);
            _resultStore.Fail(workItem.TrackingId, ex.Message);
        }
    }
}
