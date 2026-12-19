using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Domain.PdfToolkit;

namespace PdfToolkit.Api.Services;

internal sealed class PdfOperationWorker(
    IPdfOperationQueue queue,
    IPdfOperationJobStore jobs,
    IPdfToolkitService toolkit,
    ILogger<PdfOperationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            PdfOperationWorkItem workItem;
            try
            {
                workItem = await queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            await ProcessAsync(workItem, stoppingToken);
        }
    }

    private async Task ProcessAsync(PdfOperationWorkItem workItem, CancellationToken cancellationToken)
    {
        await jobs.UpdateAsync(workItem.JobId, PdfOperationJobStatus.Running, cancellationToken: cancellationToken);

        try
        {
            var results = workItem switch
            {
                MergePdfWorkItem item => new[] { await toolkit.MergeAsync(item.Command, cancellationToken) },
                SplitPdfWorkItem item => await toolkit.SplitAsync(item.Command, cancellationToken),
                CompressPdfWorkItem item => new[] { await toolkit.CompressAsync(item.Command, cancellationToken) },
                OrganizePdfWorkItem item => new[] { await toolkit.OrganizeAsync(item.Command, cancellationToken) },
                _ => throw new InvalidOperationException("The queued PDF operation type is unsupported.")
            };
            await jobs.UpdateAsync(workItem.JobId, PdfOperationJobStatus.Completed, results, cancellationToken: cancellationToken);
        }
        catch (PdfOperationException exception)
        {
            logger.LogWarning(exception, "PDF operation job {JobId} failed with {ErrorCode}.", workItem.JobId, exception.Code);
            await jobs.UpdateAsync(
                workItem.JobId,
                PdfOperationJobStatus.Failed,
                errorCode: exception.Code,
                cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "PDF operation job {JobId} failed unexpectedly.", workItem.JobId);
            await jobs.UpdateAsync(
                workItem.JobId,
                PdfOperationJobStatus.Failed,
                errorCode: "processing_failed",
                cancellationToken: cancellationToken);
        }
    }
}
