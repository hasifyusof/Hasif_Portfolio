namespace Portfolio.Application.PdfToolkit.Commands;

public sealed record SplitPdfCommand(Guid SourceDocumentId, IReadOnlyList<IReadOnlyList<int>> PageGroups);
