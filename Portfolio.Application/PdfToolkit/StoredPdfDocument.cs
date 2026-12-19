using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit;

public sealed record StoredPdfDocument(PdfDocument Document, ReadOnlyMemory<byte> Contents);
