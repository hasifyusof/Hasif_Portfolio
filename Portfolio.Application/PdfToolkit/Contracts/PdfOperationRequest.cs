using Portfolio.Application.PdfToolkit.Commands;
using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit.Contracts;

/// <summary>Request to merge two or more previously uploaded PDF documents.</summary>
public sealed record MergePdfRequest(IReadOnlyList<Guid> SourceDocumentIds, string OutputFileName)
{
    public MergePdfCommand ToCommand() => new(SourceDocumentIds, OutputFileName);
}

/// <summary>Request to split a PDF document into groups of one-based page numbers.</summary>
public sealed record SplitPdfRequest(Guid SourceDocumentId, IReadOnlyList<IReadOnlyList<int>> PageGroups)
{
    public SplitPdfCommand ToCommand() => new(SourceDocumentId, PageGroups);
}

/// <summary>Request to compress a previously uploaded PDF document.</summary>
public sealed record CompressPdfRequest(Guid SourceDocumentId, string OutputFileName)
{
    public CompressPdfCommand ToCommand() => new(SourceDocumentId, OutputFileName);
}

/// <summary>Request to reorder, rotate, remove, or extract pages from a PDF.</summary>
public sealed record OrganizePdfRequest(Guid SourceDocumentId, IReadOnlyList<PdfPageRequest> Pages, string OutputFileName)
{
    public OrganizePdfCommand ToCommand() => new(
        SourceDocumentId,
        Pages.Select(page => new PdfPage(page.Number, page.RotationDegrees)).ToArray(),
        OutputFileName);
}

/// <summary>One page selection and optional rotation in an organize operation.</summary>
public sealed record PdfPageRequest(int Number, int RotationDegrees);

/// <summary>Submission details and any output documents produced immediately.</summary>
public sealed record PdfOperationSubmissionResponse(
    Guid? JobId,
    string Status,
    IReadOnlyList<PdfDocumentResponse> Documents);

/// <summary>Current state and results for a background PDF operation.</summary>
public sealed record PdfOperationJobResponse(
    Guid Id,
    string Status,
    IReadOnlyList<PdfDocumentResponse> Documents,
    string? ErrorCode,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset ExpiresAt);
