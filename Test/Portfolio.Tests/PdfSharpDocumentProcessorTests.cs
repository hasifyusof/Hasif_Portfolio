using FluentAssertions;
using NSubstitute;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Domain.PdfToolkit;
using Portfolio.Infrastructure.PdfToolkit;
using PdfDocument = PdfSharp.Pdf.PdfDocument;
using ToolkitPage = Portfolio.Domain.PdfToolkit.PdfPage;

namespace Portfolio.Tests;

[TestClass]
public sealed class PdfSharpDocumentProcessorTests
{
    private readonly PdfSharpDocumentProcessor _processor = new(Substitute.For<IPdfTextExtractor>());

    [TestMethod]
    public async Task MergeAsync_CombinesPagesFromAllInputDocuments()
    {
        var first = CreatePdf(pageCount: 1);
        var second = CreatePdf(pageCount: 2);

        var merged = await _processor.MergeAsync(new ReadOnlyMemory<byte>[] { first, second });

        CountPages(merged).Should().Be(3);
    }

    [TestMethod]
    public async Task SplitAsync_CreatesOutputsContainingRequestedPages()
    {
        var source = CreatePdf(pageCount: 3);

        var outputs = await _processor.SplitAsync(source, new IReadOnlyList<int>[]
        {
            new[] { 2 },
            new[] { 1, 3 }
        });

        outputs.Should().HaveCount(2);
        CountPages(outputs[0]).Should().Be(1);
        CountPages(outputs[1]).Should().Be(2);
    }

    [TestMethod]
    public async Task OrganizeAsync_RetainsRequestedPageOrderAndRotation()
    {
        var source = CreatePdf(pageCount: 2);

        var organized = await _processor.OrganizeAsync(source, new[]
        {
            new ToolkitPage(2, 90),
            new ToolkitPage(1, 0)
        });

        using var document = PdfReader.Open(new MemoryStream(organized), PdfDocumentOpenMode.Import);
        Assert.AreEqual(2, document.Pages.Count);
        Assert.AreEqual(90, document.Pages[0].Rotate);
    }

    [TestMethod]
    public async Task GetPageCountAsync_RejectsUnreadablePdf()
    {
        var invalidPdf = System.Text.Encoding.ASCII.GetBytes("%PDF-invalid");

        Func<Task> act = () => _processor.GetPageCountAsync(invalidPdf);

        var exception = await act.Should().ThrowAsync<PdfOperationException>();
        exception.Which.Code.Should().Be("invalid_pdf");
    }

    private static byte[] CreatePdf(int pageCount)
    {
        using var document = new PdfDocument();
        for (var index = 0; index < pageCount; index++)
        {
            document.AddPage();
        }

        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }

    private static int CountPages(byte[] bytes)
    {
        using var document = PdfReader.Open(new MemoryStream(bytes), PdfDocumentOpenMode.Import);
        return document.Pages.Count;
    }
}
