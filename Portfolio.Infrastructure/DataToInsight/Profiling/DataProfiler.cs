using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Profiling;

public sealed class DataProfiler : IDataProfiler
{
    public DatasetProfile Profile(Dataset dataset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        var duplicateRows = new HashSet<string>(StringComparer.Ordinal);
        var duplicates = 0;
        for (var rowIndex = 0; rowIndex < dataset.Rows.Count; rowIndex++)
        {
            if ((rowIndex & 0x3ff) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var key = string.Concat(dataset.Rows[rowIndex].Select(value => value is null ? "-1:" : $"{value.Length}:{value}"));
            if (!duplicateRows.Add(key))
            {
                duplicates++;
            }
        }

        var columns = dataset.Columns.Select(column => ProfileColumn(dataset, column, cancellationToken)).ToArray();
        return new DatasetProfile(dataset.Rows.Count, dataset.Columns.Count, duplicates, columns);
    }

    private static ColumnProfile ProfileColumn(Dataset dataset, DatasetColumn column, CancellationToken cancellationToken)
    {
        var values = new List<string>(dataset.Rows.Count);
        var missing = 0;
        var numericCount = 0;
        var dateCount = 0;
        var booleanCount = 0;
        var numbers = new List<double>();
        var dates = new List<DateTimeOffset>();
        var frequencies = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var rowIndex = 0; rowIndex < dataset.Rows.Count; rowIndex++)
        {
            if ((rowIndex & 0x3ff) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var value = dataset.Rows[rowIndex][column.Index];
            if (string.IsNullOrWhiteSpace(value))
            {
                missing++;
                continue;
            }

            values.Add(value);
            frequencies[value] = frequencies.GetValueOrDefault(value) + 1;
            if (DatasetValueParser.TryNumber(value, out var number))
            {
                numericCount++;
                numbers.Add(number);
            }
            else if (DatasetValueParser.TryDate(value, out var date))
            {
                dateCount++;
                dates.Add(date);
            }
            else if (bool.TryParse(value, out _))
            {
                booleanCount++;
            }
        }

        var type = InferType(values.Count, numericCount, dateCount, booleanCount);
        var sortedNumbers = type == DatasetColumnType.Numeric ? numbers.Order().ToArray() : [];
        double? mean = null;
        double? median = null;
        double? deviation = null;
        if (sortedNumbers.Length > 0)
        {
            mean = sortedNumbers.Average();
            median = Median(sortedNumbers);
            deviation = Math.Sqrt(sortedNumbers.Sum(value => Math.Pow(value - mean.Value, 2)) / sortedNumbers.Length);
        }
        var profileFrequencies = type is DatasetColumnType.Categorical or DatasetColumnType.Boolean or DatasetColumnType.Mixed
            ? frequencies.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key, StringComparer.Ordinal).Take(10)
                .Select(pair => new CategoryFrequency(pair.Key, pair.Value)).ToArray()
            : Array.Empty<CategoryFrequency>();

        return new ColumnProfile(
            column.Index,
            column.Name,
            type,
            missing,
            dataset.Rows.Count == 0 ? 0 : 100d * missing / dataset.Rows.Count,
            frequencies.Count,
            sortedNumbers.Length == 0 ? null : sortedNumbers[0],
            sortedNumbers.Length == 0 ? null : sortedNumbers[^1],
            mean,
            median,
            deviation,
            dates.Count == 0 ? null : dates.Min(),
            dates.Count == 0 ? null : dates.Max(),
            profileFrequencies);
    }

    private static DatasetColumnType InferType(int count, int numeric, int date, int boolean)
    {
        if (count == 0)
        {
            return DatasetColumnType.Empty;
        }

        if (numeric == count)
        {
            return DatasetColumnType.Numeric;
        }

        if (date == count)
        {
            return DatasetColumnType.Date;
        }

        if (boolean == count)
        {
            return DatasetColumnType.Boolean;
        }

        var recognizedValues = numeric + date + boolean;
        var recognizedKinds = (numeric > 0 ? 1 : 0) + (date > 0 ? 1 : 0) + (boolean > 0 ? 1 : 0);
        return recognizedKinds > 1 || recognizedValues > 0 && recognizedValues < count
            ? DatasetColumnType.Mixed
            : DatasetColumnType.Categorical;
    }

    private static double Median(IReadOnlyList<double> sortedValues) => sortedValues.Count % 2 == 0
        ? (sortedValues[sortedValues.Count / 2 - 1] + sortedValues[sortedValues.Count / 2]) / 2
        : sortedValues[sortedValues.Count / 2];
}
