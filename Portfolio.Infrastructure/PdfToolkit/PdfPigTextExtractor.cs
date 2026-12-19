using Portfolio.Application.PdfToolkit.Interfaces;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Portfolio.Infrastructure.PdfToolkit;

public sealed class PdfPigTextExtractor : IPdfTextExtractor
{
    public Task<string> ExtractTextAsync(ReadOnlyMemory<byte> document, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var pdf = UglyToad.PdfPig.PdfDocument.Open(document);
        var text = string.Join(
            Environment.NewLine,
            pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(text);
    }
}
