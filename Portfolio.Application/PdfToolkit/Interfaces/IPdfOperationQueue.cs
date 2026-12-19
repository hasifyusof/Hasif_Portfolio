namespace Portfolio.Application.PdfToolkit.Interfaces;

public interface IPdfOperationQueue
{
    bool TryEnqueue(PdfOperationWorkItem workItem);

    ValueTask<PdfOperationWorkItem> DequeueAsync(CancellationToken cancellationToken);
}
