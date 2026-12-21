using System.Globalization;
using System.Text;
using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Import;

internal sealed class CsvDatasetReader(DataInsightOptions options)
{
    private long _totalCells;

    public (IReadOnlyList<DatasetColumn> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows) Read(
        ReadOnlyMemory<byte> contents,
        CancellationToken cancellationToken)
    {
        if (contents.Length > options.MaximumFileSizeBytes)
        {
            throw new DataInsightException("file_too_large", $"Choose a file no larger than {options.MaximumFileSizeBytes / (1024 * 1024)} MB.");
        }

        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(contents.Span);
        }
        catch (DecoderFallbackException exception)
        {
            throw new DataInsightException("invalid_encoding", $"The CSV file must use UTF-8 text encoding. {exception.Message}");
        }

        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        var records = Parse(text, cancellationToken);
        return DatasetTableBuilder.Build(records, options);
    }

    private List<IReadOnlyList<string?>> Parse(string text, CancellationToken cancellationToken)
    {
        var records = new List<IReadOnlyList<string?>>();
        var row = new List<string?>();
        var field = new StringBuilder();
        var inQuotes = false;
        var quoteClosed = false;

        for (var index = 0; index < text.Length; index++)
        {
            if ((index & 0x3fff) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var character = text[index];
            if (inQuotes)
            {
                if (character == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        field.Append('"');
                        index++;
                    }
                    else
                    {
                        inQuotes = false;
                        quoteClosed = true;
                    }
                }
                else
                {
                    field.Append(character);
                }

                continue;
            }

            if (character == ',')
            {
                row.Add(field.ToString());
                field.Clear();
                quoteClosed = false;
                continue;
            }

            if (character is '\r' or '\n')
            {
                if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                {
                    index++;
                }

                row.Add(field.ToString());
                AddRecord(records, row);
                row = [];
                field.Clear();
                quoteClosed = false;
                continue;
            }

            if (character == '"' && field.Length == 0 && !quoteClosed)
            {
                inQuotes = true;
                continue;
            }

            if (quoteClosed || character == '"')
            {
                throw new DataInsightException("malformed_csv", "The CSV contains an unexpected quote or characters after a quoted value.");
            }

            field.Append(character);
        }

        if (inQuotes)
        {
            throw new DataInsightException("malformed_csv", "The CSV contains a quoted value that was not closed.");
        }

        if (field.Length > 0 || row.Count > 0 || quoteClosed)
        {
            row.Add(field.ToString());
            AddRecord(records, row);
        }

        if (records.Count == 0)
        {
            throw new DataInsightException("empty_file", "The CSV file contains no records.");
        }

        return records;
    }

    private void AddRecord(List<IReadOnlyList<string?>> records, List<string?> row)
    {
        if (row.All(string.IsNullOrWhiteSpace))
        {
            return;
        }

        if (row.Count > options.MaximumColumns)
        {
            throw new DataInsightException("too_many_columns", $"The file exceeds the limit of {options.MaximumColumns} columns.");
        }

        if (records.Count >= options.MaximumRows + 1)
        {
            throw new DataInsightException("too_many_rows", $"The file exceeds the limit of {options.MaximumRows} data rows.");
        }

        _totalCells += row.Count;
        if (_totalCells > options.MaximumCells)
        {
            throw new DataInsightException("too_many_cells", $"The file exceeds the limit of {options.MaximumCells} cells.");
        }

        records.Add(row.ToArray());
    }
}
