namespace Portfolio.Domain.PdfToolkit;

public sealed record PdfDocument(
    Guid Id,
    string FileName,
    long SizeInBytes,
    int PageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);
