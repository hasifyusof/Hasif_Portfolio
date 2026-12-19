namespace Portfolio.Application.PdfToolkit.Contracts;

/// <summary>Metadata for a PDF document stored temporarily in memory.</summary>
public sealed record PdfDocumentResponse(
    Guid Id,
    string FileName,
    long SizeInBytes,
    int PageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);
