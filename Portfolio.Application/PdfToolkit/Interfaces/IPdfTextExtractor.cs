namespace Portfolio.Application.PdfToolkit.Interfaces;

public interface IPdfTextExtractor
{
    Task<string> ExtractTextAsync(ReadOnlyMemory<byte> document, CancellationToken cancellationToken = default);
}
