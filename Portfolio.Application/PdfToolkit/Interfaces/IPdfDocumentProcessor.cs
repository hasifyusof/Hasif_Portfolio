using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit.Interfaces;

public interface IPdfDocumentProcessor
{
    Task<int> GetPageCountAsync(ReadOnlyMemory<byte> pdf, CancellationToken cancellationToken = default);

    Task<byte[]> MergeAsync(IReadOnlyList<ReadOnlyMemory<byte>> documents, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<byte[]>> SplitAsync(
        ReadOnlyMemory<byte> document,
        IReadOnlyList<IReadOnlyList<int>> pageGroups,
        CancellationToken cancellationToken = default);

    Task<byte[]> CompressAsync(ReadOnlyMemory<byte> document, CancellationToken cancellationToken = default);

    Task<byte[]> OrganizeAsync(
        ReadOnlyMemory<byte> document,
        IReadOnlyList<PdfPage> pages,
        CancellationToken cancellationToken = default);

    Task<string> ExtractTextAsync(ReadOnlyMemory<byte> document, CancellationToken cancellationToken = default);
}
