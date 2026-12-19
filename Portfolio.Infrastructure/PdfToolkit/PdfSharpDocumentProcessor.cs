using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Portfolio.Application.PdfToolkit.Interfaces;
using PdfDocument = PdfSharp.Pdf.PdfDocument;
using PdfPageModel = Portfolio.Domain.PdfToolkit.PdfPage;
using PdfOperationException = Portfolio.Domain.PdfToolkit.PdfOperationException;

namespace Portfolio.Infrastructure.PdfToolkit;

public sealed class PdfSharpDocumentProcessor(IPdfTextExtractor textExtractor) : IPdfDocumentProcessor
{
    public Task<int> GetPageCountAsync(ReadOnlyMemory<byte> pdf, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var source = OpenPdf(pdf);
        return Task.FromResult(source.Pages.Count);
    }

    public Task<byte[]> MergeAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> documents,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documents);
        if (documents.Count < 2)
        {
            throw new PdfOperationException("invalid_document_count", "Merge requires at least two PDF documents.");
        }

        using var output = CreateOutputDocument();
        foreach (var bytes in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var source = OpenPdf(bytes);
            foreach (var page in source.Pages)
            {
                output.AddPage(page);
            }
        }

        return Task.FromResult(Save(output));
    }

    public Task<IReadOnlyList<byte[]>> SplitAsync(
        ReadOnlyMemory<byte> document,
        IReadOnlyList<IReadOnlyList<int>> pageGroups,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pageGroups);
        if (pageGroups.Count == 0 || pageGroups.Any(group => group.Count == 0))
        {
            throw new PdfOperationException("invalid_page_groups", "Split requires at least one non-empty page group.");
        }

        using var source = OpenPdf(document);
        var outputs = new List<byte[]>(pageGroups.Count);
        foreach (var group in pageGroups)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var output = CreateOutputDocument();
            foreach (var pageNumber in group)
            {
                ValidatePageNumber(pageNumber, source.Pages.Count);
                output.AddPage(source.Pages[pageNumber - 1]);
            }

            outputs.Add(Save(output));
        }

        return Task.FromResult<IReadOnlyList<byte[]>>(outputs);
    }

    public Task<byte[]> CompressAsync(ReadOnlyMemory<byte> document, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var source = OpenPdf(document);
        using var output = CreateOutputDocument();
        foreach (var page in source.Pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            output.AddPage(page);
        }

        output.Options.CompressContentStreams = true;
        output.Options.NoCompression = false;
        return Task.FromResult(Save(output));
    }

    public Task<byte[]> OrganizeAsync(
        ReadOnlyMemory<byte> document,
        IReadOnlyList<PdfPageModel> pages,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (pages.Count == 0)
        {
            throw new PdfOperationException("empty_page_selection", "At least one page must be retained.");
        }

        using var source = OpenPdf(document);
        if (pages.Select(page => page.Number).Distinct().Count() != pages.Count)
        {
            throw new PdfOperationException("duplicate_page", "Each source page can be included only once.");
        }

        using var output = CreateOutputDocument();
        foreach (var page in pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidatePageNumber(page.Number, source.Pages.Count);
            var copiedPage = output.AddPage(source.Pages[page.Number - 1]);
            copiedPage.Rotate = page.RotationDegrees;
        }

        return Task.FromResult(Save(output));
    }

    public Task<string> ExtractTextAsync(ReadOnlyMemory<byte> document, CancellationToken cancellationToken = default) =>
        textExtractor.ExtractTextAsync(document, cancellationToken);

    private static PdfDocument OpenPdf(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            throw new PdfOperationException("empty_document", "The PDF document is empty.");
        }

        try
        {
            return PdfReader.Open(new MemoryStream(bytes.ToArray()), PdfDocumentOpenMode.Import);
        }
        catch (Exception exception) when (exception is PdfReaderException or InvalidOperationException)
        {
            throw new PdfOperationException("invalid_pdf", "The provided file is not a readable PDF document.", exception);
        }
    }

    private static PdfDocument CreateOutputDocument()
    {
        var document = new PdfDocument();
        document.Options.CompressContentStreams = true;
        return document;
    }

    private static byte[] Save(PdfDocument document)
    {
        using var output = new MemoryStream();
        document.Save(output, closeStream: false);
        return output.ToArray();
    }

    private static void ValidatePageNumber(int pageNumber, int pageCount)
    {
        if (pageNumber < 1 || pageNumber > pageCount)
        {
            throw new PdfOperationException("page_out_of_range", $"Page number {pageNumber} is outside the document page range.");
        }
    }
}
