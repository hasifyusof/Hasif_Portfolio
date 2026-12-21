using System.IO.Compression;
using System.Text;
using FluentAssertions;
using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Import;

namespace Portfolio.Tests;

[TestClass]
public sealed class DataImportServiceTests
{
    private readonly DataImportService _service = new(new DataInsightOptions());

    [TestMethod]
    public async Task ImportAsync_CsvParsesQuotedFieldsAndMissingValues()
    {
        var csv = "Name,Amount\r\n\"Ana, Lee\",12\r\nBob,\r\n";

        var result = await _service.ImportAsync("sample.csv", Encoding.UTF8.GetBytes(csv));

        result.Columns.Select(column => column.Name).Should().Equal("Name", "Amount");
        result.Rows.Should().HaveCount(2);
        result.Rows[0].Should().Equal("Ana, Lee", "12");
        result.Rows[1].Should().Equal("Bob", null);
    }

    [TestMethod]
    public async Task ImportAsync_HeaderlessNumericCsvUsesGeneratedColumnNamesAndKeepsFirstRow()
    {
        var result = await _service.ImportAsync("headerless.csv", Encoding.UTF8.GetBytes("1,2\n3,4\n"));

        result.Columns.Select(column => column.Name).Should().Equal("Column 1", "Column 2");
        result.Rows.Should().HaveCount(2);
        result.Rows[0].Should().Equal("1", "2");
    }

    [TestMethod]
    public async Task ImportAsync_XlsxReadsFirstWorksheetAndSharedStrings()
    {
        var contents = CreateWorkbook();

        var result = await _service.ImportAsync("sample.xlsx", contents);

        result.Columns.Select(column => column.Name).Should().Equal("Name", "Amount");
        result.Rows.Should().HaveCount(2);
        result.Rows[0].Should().Equal("Ari", "15");
        result.Rows[1].Should().Equal("Bea", "20");
    }

    [TestMethod]
    public async Task ImportAsync_RejectsMalformedCsvAndMismatchedExtensions()
    {
        var malformed = () => _service.ImportAsync("bad.csv", Encoding.UTF8.GetBytes("Name,Note\nA,\"unfinished\n"));
        var mismatched = () => _service.ImportAsync("bad.xlsx", Encoding.UTF8.GetBytes("Name,Value\nA,1\n"));

        await malformed.Should().ThrowAsync<DataInsightException>().Where(exception => exception.Code == "malformed_csv");
        await mismatched.Should().ThrowAsync<DataInsightException>().Where(exception => exception.Code == "invalid_file_content");
    }

    [TestMethod]
    public async Task ImportAsync_RejectsEmptyFileAndUnsupportedExtension()
    {
        var empty = () => _service.ImportAsync("empty.csv", ReadOnlyMemory<byte>.Empty);
        var unsupported = () => _service.ImportAsync("dataset.xls", Encoding.UTF8.GetBytes("value\n1"));

        await empty.Should().ThrowAsync<DataInsightException>().Where(exception => exception.Code == "empty_file");
        await unsupported.Should().ThrowAsync<DataInsightException>().Where(exception => exception.Code == "unsupported_file_type");
    }

    [TestMethod]
    public async Task ImportAsync_RejectsRaggedRowsWithExtraColumns()
    {
        var invalid = () => _service.ImportAsync("ragged.csv", Encoding.UTF8.GetBytes("Name,Amount\nA,1,extra\n"));

        await invalid.Should().ThrowAsync<DataInsightException>().Where(exception => exception.Code == "inconsistent_columns");
    }

    private static byte[] CreateWorkbook()
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(archive, "xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Sheet1" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);
            AddEntry(archive, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="worksheet" Target="worksheets/sheet1.xml"/></Relationships>
                """);
            AddEntry(archive, "xl/sharedStrings.xml", """
                <sst xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><si><t>Name</t></si><si><t>Amount</t></si><si><t>Ari</t></si><si><t>Bea</t></si></sst>
                """);
            AddEntry(archive, "xl/worksheets/sheet1.xml", """
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>
                  <row r="1"><c r="A1" t="s"><v>0</v></c><c r="B1" t="s"><v>1</v></c></row>
                  <row r="2"><c r="A2" t="s"><v>2</v></c><c r="B2"><v>15</v></c></row>
                  <row r="3"><c r="A3" t="s"><v>3</v></c><c r="B3"><v>20</v></c></row>
                </sheetData></worksheet>
                """);
        }

        return stream.ToArray();
    }

    private static void AddEntry(ZipArchive archive, string path, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}
