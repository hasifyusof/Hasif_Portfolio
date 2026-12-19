using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit;

public enum PdfOperationJobStatus
{
    Queued,
    Running,
    Completed,
    Failed
}

public sealed record PdfOperationJob(
    Guid Id,
    PdfOperationJobStatus Status,
    IReadOnlyList<PdfDocument> Results,
    string? ErrorCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset ExpiresAt);
