using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Import;

public sealed class DataImportService(DataInsightOptions options) : IDataImportService
{
    public Task<(IReadOnlyList<DatasetColumn> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows)> ImportAsync(
        string fileName,
        ReadOnlyMemory<byte> contents,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        cancellationToken.ThrowIfCancellationRequested();
        if (contents.IsEmpty)
        {
            throw new DataInsightException("empty_file", "Choose a file that contains data.");
        }

        var extension = Path.GetExtension(fileName);
        var result = extension.ToLowerInvariant() switch
        {
            ".csv" when !IsZip(contents.Span) => new CsvDatasetReader(options).Read(contents, cancellationToken),
            ".xlsx" when IsZip(contents.Span) => new XlsxDatasetReader(options).Read(contents, cancellationToken),
            ".csv" or ".xlsx" => throw new DataInsightException("invalid_file_content", "The file content does not match its .csv or .xlsx extension."),
            _ => throw new DataInsightException("unsupported_file_type", "Choose an Excel .xlsx or CSV .csv file.")
        };

        return Task.FromResult(result);
    }

    private static bool IsZip(ReadOnlySpan<byte> contents) => contents.Length >= 4
        && contents[0] == 0x50 && contents[1] == 0x4B
        && contents[2] is 0x03 or 0x05 or 0x07
        && contents[3] is 0x04 or 0x06 or 0x08;
}
