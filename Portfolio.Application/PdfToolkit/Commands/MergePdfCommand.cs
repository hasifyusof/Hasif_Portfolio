namespace Portfolio.Application.PdfToolkit.Commands;

public sealed record MergePdfCommand(IReadOnlyList<Guid> SourceDocumentIds, string OutputFileName);
