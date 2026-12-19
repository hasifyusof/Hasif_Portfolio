using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit.Interfaces;

public interface IPdfDocumentStore
{
    Task<StoredPdfDocument> SaveAsync(
        string fileName,
        ReadOnlyMemory<byte> contents,
        int pageCount,
        CancellationToken cancellationToken = default);

    Task<StoredPdfDocument?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
