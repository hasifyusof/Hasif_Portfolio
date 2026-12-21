using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Import;

internal sealed class XlsxDatasetReader(DataInsightOptions options)
{
    private const long MaximumExpandedWorkbookBytes = 32 * 1024 * 1024;
    private const long MaximumMetadataXmlBytes = 2 * 1024 * 1024;
    private static readonly XNamespace SpreadsheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelationshipNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelationshipNamespace = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly Regex DateFormatTokens = new(@"(?i)(\[[hms]+\]|[ymd])", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public (IReadOnlyList<DatasetColumn> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows) Read(
        ReadOnlyMemory<byte> contents,
        CancellationToken cancellationToken)
    {
        try
        {
            if (contents.Length > options.MaximumFileSizeBytes)
            {
                throw new DataInsightException("file_too_large", $"Choose a file no larger than {options.MaximumFileSizeBytes / (1024 * 1024)} MB.");
            }

            using var stream = new MemoryStream(contents.ToArray(), writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
            if (archive.Entries.Sum(entry => entry.Length) > MaximumExpandedWorkbookBytes)
            {
                throw new DataInsightException("workbook_too_large", "The expanded Excel workbook exceeds the supported size limit.");
            }

            var workbookEntry = GetRequiredEntry(archive, "xl/workbook.xml");
            var workbook = LoadXml(workbookEntry);
            var firstSheet = workbook.Root?.Element(SpreadsheetNamespace + "sheets")?.Elements(SpreadsheetNamespace + "sheet").FirstOrDefault();
            var relationshipId = (string?)firstSheet?.Attribute(RelationshipNamespace + "id");
            if (string.IsNullOrWhiteSpace(relationshipId))
            {
                throw new DataInsightException("missing_worksheet", "The Excel workbook does not contain a readable worksheet.");
            }

            var relationships = LoadXml(GetRequiredEntry(archive, "xl/_rels/workbook.xml.rels"));
            var target = relationships.Root?.Elements(PackageRelationshipNamespace + "Relationship")
                .FirstOrDefault(element => string.Equals((string?)element.Attribute("Id"), relationshipId, StringComparison.Ordinal))?
                .Attribute("Target")?.Value;
            if (string.IsNullOrWhiteSpace(target))
            {
                throw new DataInsightException("missing_worksheet", "The first Excel worksheet could not be located.");
            }

            var worksheetPath = ResolveWorksheetPath(target);
            var sharedStrings = ReadSharedStrings(archive);
            var dateStyleIndexes = ReadDateStyleIndexes(archive);
            var records = ReadRows(GetRequiredEntry(archive, worksheetPath), sharedStrings, dateStyleIndexes, options, cancellationToken);
            return DatasetTableBuilder.Build(records, options);
        }
        catch (DataInsightException)
        {
            throw;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or XmlException or ArgumentException or FormatException or OverflowException)
        {
            throw new DataInsightException("malformed_xlsx", "The Excel workbook is malformed, unsupported, or could not be read.");
        }
    }

    private static List<IReadOnlyList<string?>> ReadRows(
        ZipArchiveEntry worksheetEntry,
        IReadOnlyList<string> sharedStrings,
        IReadOnlySet<int> dateStyleIndexes,
        DataInsightOptions options,
        CancellationToken cancellationToken)
    {
        var rows = new List<IReadOnlyList<string?>>();
        long totalCells = 0;
        using var stream = worksheetEntry.Open();
        using var reader = XmlReader.Create(stream, CreateReaderSettings(MaximumExpandedWorkbookBytes));
        while (!reader.EOF)
        {
            if (reader.NodeType != XmlNodeType.Element
                || reader.LocalName != "row"
                || reader.NamespaceURI != SpreadsheetNamespace.NamespaceName)
            {
                reader.Read();
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var rowElement = (XElement)XNode.ReadFrom(reader);
            var cells = new SortedDictionary<int, string?>();
            var fallbackIndex = 0;
            foreach (var cell in rowElement.Elements(SpreadsheetNamespace + "c"))
            {
                var columnIndex = GetColumnIndex((string?)cell.Attribute("r")) ?? fallbackIndex;
                if (columnIndex < 0 || columnIndex >= options.MaximumColumns)
                {
                    throw new DataInsightException("too_many_columns", $"The file exceeds the limit of {options.MaximumColumns} columns.");
                }

                fallbackIndex = columnIndex + 1;
                var value = (string?)cell.Element(SpreadsheetNamespace + "v");
                var cellType = (string?)cell.Attribute("t");
                string? cellValue = cellType switch
                {
                    "inlineStr" => string.Concat(cell.Descendants(SpreadsheetNamespace + "t").Select(text => text.Value)),
                    "s" when int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var sharedIndex)
                        && sharedIndex >= 0 && sharedIndex < sharedStrings.Count => sharedStrings[sharedIndex],
                    "b" => value == "1" ? "true" : value == "0" ? "false" : value,
                    "d" => ParseExcelDate(value),
                    _ => ConvertCellValue(value, cell.Attribute("s"), dateStyleIndexes)
                };
                if (!string.IsNullOrEmpty(cellValue))
                {
                    cells[columnIndex] = cellValue;
                }
            }

            if (cells.Count == 0)
            {
                continue;
            }

            var width = cells.Keys.Max() + 1;
            if (width > options.MaximumColumns)
            {
                throw new DataInsightException("too_many_columns", $"The file exceeds the limit of {options.MaximumColumns} columns.");
            }

            if (rows.Count >= options.MaximumRows + 1)
            {
                throw new DataInsightException("too_many_rows", $"The file exceeds the limit of {options.MaximumRows} data rows.");
            }

            totalCells += width;
            if (totalCells > options.MaximumCells)
            {
                throw new DataInsightException("too_many_cells", $"The file exceeds the limit of {options.MaximumCells} cells.");
            }

            var values = new string?[width];
            foreach (var (index, value) in cells)
            {
                values[index] = value;
            }

            rows.Add(values);
        }

        if (rows.Count == 0)
        {
            throw new DataInsightException("empty_file", "The Excel worksheet contains no data.");
        }

        return rows;
    }

    private static string? ConvertCellValue(string? value, XAttribute? styleAttribute, IReadOnlySet<int> dateStyleIndexes)
    {
        if (value is null)
        {
            return null;
        }

        if (int.TryParse(styleAttribute?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var styleIndex)
            && dateStyleIndexes.Contains(styleIndex)
            && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var serial))
        {
            try
            {
                var date = DateTime.FromOADate(serial);
                if (serial >= 60)
                {
                    date = date.AddDays(-1);
                }

                return date.ToString("O", CultureInfo.InvariantCulture);
            }
            catch (ArgumentException)
            {
                return value;
            }
        }

        return value;
    }

    private static string? ParseExcelDate(string? value) => DateTimeOffset.TryParse(
        value,
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal,
        out var date)
        ? date.ToString("O", CultureInfo.InvariantCulture)
        : value;

    private List<string> ReadSharedStrings(ZipArchive archive)
    {
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry is null)
        {
            return [];
        }

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, CreateReaderSettings(MaximumExpandedWorkbookBytes));
        var values = new List<string>();
        while (!reader.EOF)
        {
            if (reader.NodeType != XmlNodeType.Element
                || reader.LocalName != "si"
                || reader.NamespaceURI != SpreadsheetNamespace.NamespaceName)
            {
                reader.Read();
                continue;
            }

            var item = (XElement)XNode.ReadFrom(reader);
            values.Add(string.Concat(item.Descendants(SpreadsheetNamespace + "t").Select(text => text.Value)));
            if (values.Count > options.MaximumCells)
            {
                throw new DataInsightException("too_many_cells", $"The file exceeds the limit of {options.MaximumCells} cells.");
            }

            continue;
        }

        return values;
    }

    private static HashSet<int> ReadDateStyleIndexes(ZipArchive archive)
    {
        var entry = archive.GetEntry("xl/styles.xml");
        if (entry is null)
        {
            return [];
        }

        var document = LoadXml(entry);
        var customFormats = document.Root?.Element(SpreadsheetNamespace + "numFmts")?
            .Elements(SpreadsheetNamespace + "numFmt")
            .Select(element => (Id: (int?)element.Attribute("numFmtId"), Code: (string?)element.Attribute("formatCode")))
            .Where(item => item.Id.HasValue && item.Code is not null)
            .ToDictionary(item => item.Id.GetValueOrDefault(), item => item.Code ?? string.Empty) ?? [];
        var cellFormats = document.Root?.Element(SpreadsheetNamespace + "cellXfs")?.Elements(SpreadsheetNamespace + "xf").ToArray() ?? [];
        var result = new HashSet<int>();
        for (var index = 0; index < cellFormats.Length; index++)
        {
            var formatId = (int?)cellFormats[index].Attribute("numFmtId") ?? 0;
            if (formatId is >= 14 and <= 22 or >= 27 and <= 36 or >= 45 and <= 47 or >= 50 and <= 58
                || customFormats.TryGetValue(formatId, out var code) && DateFormatTokens.IsMatch(code))
            {
                result.Add(index);
            }
        }

        return result;
    }

    private static XDocument LoadXml(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, CreateReaderSettings(MaximumMetadataXmlBytes));
        return XDocument.Load(reader, LoadOptions.None);
    }

    private static XmlReaderSettings CreateReaderSettings(long maximumCharacters) => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = maximumCharacters
    };

    private static ZipArchiveEntry GetRequiredEntry(ZipArchive archive, string path) =>
        archive.GetEntry(path) ?? throw new DataInsightException("malformed_xlsx", "A required Excel workbook part is missing.");

    private static string ResolveWorksheetPath(string target)
    {
        var normalizedTarget = target.Replace('\\', '/');
        var segments = normalizedTarget.StartsWith("/", StringComparison.Ordinal) ? new List<string>() : new List<string> { "xl" };
        foreach (var segment in normalizedTarget.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".")
            {
                continue;
            }

            if (segment == "..")
            {
                if (segments.Count <= 1)
                {
                    throw new DataInsightException("malformed_xlsx", "The worksheet path is invalid.");
                }

                segments.RemoveAt(segments.Count - 1);
                continue;
            }

            segments.Add(segment);
        }

        return string.Join('/', segments);
    }

    private static int? GetColumnIndex(string? cellReference)
    {
        if (string.IsNullOrWhiteSpace(cellReference))
        {
            return null;
        }

        var result = 0;
        var found = false;
        foreach (var character in cellReference)
        {
            if (!char.IsAsciiLetter(character))
            {
                break;
            }

            result = checked(result * 26 + char.ToUpperInvariant(character) - 'A' + 1);
            found = true;
        }

        return found ? result - 1 : null;
    }
}
