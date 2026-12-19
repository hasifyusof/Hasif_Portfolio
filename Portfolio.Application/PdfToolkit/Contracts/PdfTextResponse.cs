namespace Portfolio.Application.PdfToolkit.Contracts;

/// <summary>Extracted text from a PDF document.</summary>
public sealed record PdfTextResponse(Guid DocumentId, string Text);
