using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Import;

internal static class DatasetTableBuilder
{
    public static (IReadOnlyList<DatasetColumn> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows) Build(
        IReadOnlyList<IReadOnlyList<string?>> records,
        DataInsightOptions options)
    {
        var firstRecord = records.FirstOrDefault();
        if (firstRecord is null || firstRecord.All(string.IsNullOrWhiteSpace))
        {
            throw new DataInsightException("missing_headers", "The file must contain a header row and at least one data row.");
        }

        var firstIsData = firstRecord.All(IsTypedValue);
        var headerValues = firstIsData
            ? Enumerable.Range(1, firstRecord.Count).Select(index => $"Column {index}").ToArray()
            : firstRecord.Select(value => value?.Trim() ?? string.Empty).ToArray();
        if (headerValues.Length > options.MaximumColumns)
        {
            throw new DataInsightException("too_many_columns", $"The file exceeds the limit of {options.MaximumColumns} columns.");
        }

        var columns = new List<DatasetColumn>(headerValues.Length);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < headerValues.Length; index++)
        {
            var baseName = string.IsNullOrWhiteSpace(headerValues[index]) ? $"Column {index + 1}" : headerValues[index];
            var name = baseName;
            var suffix = 2;
            while (!names.Add(name))
            {
                name = $"{baseName} ({suffix++})";
            }

            columns.Add(new DatasetColumn(index, name));
        }

        var dataRecords = firstIsData ? records : records.Skip(1).ToArray();
        if (dataRecords.Count > options.MaximumRows)
        {
            throw new DataInsightException("too_many_rows", $"The file exceeds the limit of {options.MaximumRows} data rows.");
        }

        if ((long)dataRecords.Count * columns.Count > options.MaximumCells)
        {
            throw new DataInsightException("too_many_cells", $"The file exceeds the limit of {options.MaximumCells} cells.");
        }

        var rows = new List<IReadOnlyList<string?>>(dataRecords.Count);
        foreach (var record in dataRecords)
        {
            if (record.Count > columns.Count)
            {
                throw new DataInsightException("inconsistent_columns", "A data row contains more values than the header. Check the file for malformed rows.");
            }

            var row = new string?[columns.Count];
            for (var index = 0; index < record.Count; index++)
            {
                row[index] = string.IsNullOrWhiteSpace(record[index]) ? null : record[index]!.Trim();
            }

            rows.Add(row);
        }

        return (columns, rows);
    }

    private static bool IsTypedValue(string? value) =>
        double.TryParse(value, System.Globalization.NumberStyles.Float | System.Globalization.NumberStyles.AllowThousands, System.Globalization.CultureInfo.InvariantCulture, out _)
        || DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out _)
        || bool.TryParse(value, out _);
}
