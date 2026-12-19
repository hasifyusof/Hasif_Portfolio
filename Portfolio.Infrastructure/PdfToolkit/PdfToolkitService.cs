using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Commands;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Infrastructure.PdfToolkit;

public sealed class PdfToolkitService(
    IPdfDocumentStore store,
    IPdfDocumentProcessor processor,
    PdfToolkitOptions options) : IPdfToolkitService
{
    public async Task<PdfDocument> UploadAsync(
        string fileName,
        ReadOnlyMemory<byte> contents,
        CancellationToken cancellationToken = default)
    {
        ValidatePdfHeader(contents);
        var pageCount = await processor.GetPageCountAsync(contents, cancellationToken);
        ValidatePageCount(pageCount);

        return (await store.SaveAsync(fileName, contents, pageCount, cancellationToken)).Document;
    }

    public Task<StoredPdfDocument?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        store.GetAsync(id, cancellationToken);

    public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default) =>
        store.RemoveAsync(id, cancellationToken);

    public async Task<long> GetTotalInputSizeAsync(
        IReadOnlyList<Guid> documentIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentIds);
        ValidateFileCount(documentIds.Count, 1);

        long totalSize = 0;
        foreach (var id in documentIds)
        {
            var document = await GetRequiredAsync(id, cancellationToken);
            totalSize = checked(totalSize + document.Document.SizeInBytes);
        }

        return totalSize;
    }

    public async Task<PdfDocument> MergeAsync(MergePdfCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ValidateFileCount(command.SourceDocumentIds.Count, 2);
        var sources = await GetRequiredDocumentsAsync(command.SourceDocumentIds, cancellationToken);
        var contents = sources.Select(source => source.Contents).ToArray();
        var merged = await processor.MergeAsync(contents, cancellationToken);
        var pageCount = await processor.GetPageCountAsync(merged, cancellationToken);
        ValidatePageCount(pageCount);
        return (await store.SaveAsync(command.OutputFileName, merged, pageCount, cancellationToken)).Document;
    }

    public async Task<IReadOnlyList<PdfDocument>> SplitAsync(SplitPdfCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var source = await GetRequiredAsync(command.SourceDocumentId, cancellationToken);
        if (command.PageGroups.Count > options.MaximumFilesPerOperation)
        {
            throw new PdfOperationException("too_many_outputs", "The split would produce more files than allowed per operation.");
        }

        var contents = await processor.SplitAsync(source.Contents, command.PageGroups, cancellationToken);
        var outputs = new List<PdfDocument>(contents.Count);
        for (var index = 0; index < contents.Count; index++)
        {
            var fileName = Path.GetFileNameWithoutExtension(source.Document.FileName) + $"-part-{index + 1}.pdf";
            var pageCount = await processor.GetPageCountAsync(contents[index], cancellationToken);
            var output = await store.SaveAsync(fileName, contents[index], pageCount, cancellationToken);
            outputs.Add(output.Document);
        }

        return outputs;
    }

    public async Task<PdfDocument> CompressAsync(CompressPdfCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var source = await GetRequiredAsync(command.SourceDocumentId, cancellationToken);
        var compressed = await processor.CompressAsync(source.Contents, cancellationToken);
        var pageCount = await processor.GetPageCountAsync(compressed, cancellationToken);
        return (await store.SaveAsync(command.OutputFileName, compressed, pageCount, cancellationToken)).Document;
    }

    public async Task<PdfDocument> OrganizeAsync(OrganizePdfCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var source = await GetRequiredAsync(command.SourceDocumentId, cancellationToken);
        var organized = await processor.OrganizeAsync(source.Contents, command.Pages, cancellationToken);
        var pageCount = await processor.GetPageCountAsync(organized, cancellationToken);
        return (await store.SaveAsync(command.OutputFileName, organized, pageCount, cancellationToken)).Document;
    }

    public async Task<string> ExtractTextAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var source = await GetRequiredAsync(id, cancellationToken);
        return await processor.ExtractTextAsync(source.Contents, cancellationToken);
    }

    private async Task<IReadOnlyList<StoredPdfDocument>> GetRequiredDocumentsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        var documents = new List<StoredPdfDocument>(ids.Count);
        foreach (var id in ids)
        {
            documents.Add(await GetRequiredAsync(id, cancellationToken));
        }

        return documents;
    }

    private async Task<StoredPdfDocument> GetRequiredAsync(Guid id, CancellationToken cancellationToken) =>
        await store.GetAsync(id, cancellationToken)
        ?? throw new PdfOperationException("document_not_found", "The document was not found or has expired.");

    private void ValidatePageCount(int count)
    {
        if (count > options.MaximumPageCount)
        {
            throw new PdfOperationException("too_many_pages", "The PDF exceeds the configured page count limit.");
        }
    }

    private void ValidateFileCount(int count, int minimum)
    {
        if (count < minimum)
        {
            throw new PdfOperationException("invalid_file_count", $"This operation requires at least {minimum} document(s).");
        }

        if (count > options.MaximumFilesPerOperation)
        {
            throw new PdfOperationException("too_many_files", "The operation exceeds the configured file count limit.");
        }
    }

    private static void ValidatePdfHeader(ReadOnlyMemory<byte> contents)
    {
        ReadOnlySpan<byte> signature = "%PDF-"u8;
        var header = contents.Span[..Math.Min(contents.Length, 1024)];
        if (header.IndexOf(signature) < 0)
        {
            throw new PdfOperationException("invalid_pdf", "The uploaded file does not have a PDF signature.");
        }
    }
}
