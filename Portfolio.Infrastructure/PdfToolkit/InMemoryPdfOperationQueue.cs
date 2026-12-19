using System.Threading.Channels;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;

namespace Portfolio.Infrastructure.PdfToolkit;

public sealed class InMemoryPdfOperationQueue : IPdfOperationQueue
{
    private readonly Channel<PdfOperationWorkItem> _queue;

    public InMemoryPdfOperationQueue(PdfToolkitOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _queue = Channel.CreateBounded<PdfOperationWorkItem>(new BoundedChannelOptions(options.MaximumQueuedOperations)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    public bool TryEnqueue(PdfOperationWorkItem workItem)
    {
        ArgumentNullException.ThrowIfNull(workItem);
        return _queue.Writer.TryWrite(workItem);
    }

    public ValueTask<PdfOperationWorkItem> DequeueAsync(CancellationToken cancellationToken) =>
        _queue.Reader.ReadAsync(cancellationToken);
}
