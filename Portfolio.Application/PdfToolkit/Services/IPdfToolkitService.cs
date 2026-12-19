using Portfolio.Application.PdfToolkit.Commands;
using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit.Services;

public interface IPdfToolkitService
{
    Task<PdfDocument> UploadAsync(string fileName, ReadOnlyMemory<byte> contents, CancellationToken cancellationToken = default);

    Task<StoredPdfDocument?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default);

    Task<long> GetTotalInputSizeAsync(IReadOnlyList<Guid> documentIds, CancellationToken cancellationToken = default);

    Task<string> ExtractTextAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PdfDocument> MergeAsync(MergePdfCommand command, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PdfDocument>> SplitAsync(SplitPdfCommand command, CancellationToken cancellationToken = default);

    Task<PdfDocument> CompressAsync(CompressPdfCommand command, CancellationToken cancellationToken = default);

    Task<PdfDocument> OrganizeAsync(OrganizePdfCommand command, CancellationToken cancellationToken = default);
}
