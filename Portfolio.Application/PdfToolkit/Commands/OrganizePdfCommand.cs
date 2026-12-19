using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Application.PdfToolkit.Commands;

public sealed record OrganizePdfCommand(
    Guid SourceDocumentId,
    IReadOnlyList<PdfPage> Pages,
    string OutputFileName);
