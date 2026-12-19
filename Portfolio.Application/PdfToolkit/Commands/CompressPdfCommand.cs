namespace Portfolio.Application.PdfToolkit.Commands;

public sealed record CompressPdfCommand(Guid SourceDocumentId, string OutputFileName);
