namespace Portfolio.Application.PdfToolkit.Interfaces;

public interface IPdfOperationJobStore
{
    Task<PdfOperationJob> CreateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PdfOperationJob?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PdfOperationJob> UpdateAsync(
        Guid id,
        PdfOperationJobStatus status,
        IReadOnlyList<Portfolio.Domain.PdfToolkit.PdfDocument>? results = null,
        string? errorCode = null,
        CancellationToken cancellationToken = default);
}
