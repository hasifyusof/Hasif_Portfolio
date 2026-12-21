using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Profiling;

namespace Portfolio.Infrastructure.DataToInsight.Analytics;

public sealed class DataAnalysisService(DataInsightOptions options) : IDataAnalysisService
{
    public IReadOnlyList<DataInsight> Analyze(Dataset dataset, DatasetProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(profile);
        var insights = new List<DataInsight>();
        var totalMissing = profile.Columns.Sum(column => column.MissingValues);
        if (totalMissing > 0)
        {
            insights.Add(new DataInsight(
                "missing-values",
                "Some values are missing",
                $"{totalMissing:N0} cells are empty across {profile.Columns.Count(column => column.MissingValues > 0)} column(s).",
                DataInsightCategory.DataQuality,
                profile.Columns.Where(column => column.MissingValues > 0).Select(column => column.Name).ToArray(),
                new Dictionary<string, string> { ["missingCells"] = totalMissing.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
        }

        if (profile.DuplicateRows > 0)
        {
            insights.Add(new DataInsight(
                "duplicate-rows",
                "Duplicate rows found",
                $"{profile.DuplicateRows:N0} row(s) repeat an earlier row exactly.",
                DataInsightCategory.DataQuality,
                Array.Empty<string>(),
                new Dictionary<string, string> { ["duplicateRows"] = profile.DuplicateRows.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
        }

        foreach (var column in profile.Columns.Where(column => column.DataType == DatasetColumnType.Numeric))
        {
            if (column.Minimum is not double minimum || column.Maximum is not double maximum || column.Mean is not double average)
            {
                continue;
            }

            insights.Add(new DataInsight(
                $"range-{column.Index}",
                $"{column.Name}: lowest and highest values",
                $"Values range from {minimum:G6} to {maximum:G6}; the average is {average:G6}.",
                DataInsightCategory.Summary,
                [column.Name],
                new Dictionary<string, string>
                {
                    ["minimum"] = minimum.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["maximum"] = maximum.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["mean"] = average.ToString("G17", System.Globalization.CultureInfo.InvariantCulture)
                }));

            AddOutlierInsight(dataset, column, insights, cancellationToken);
        }

        foreach (var column in profile.Columns.Where(column => (column.DataType is DatasetColumnType.Categorical or DatasetColumnType.Mixed) && column.UniqueValues > 0))
        {
            var top = column.Frequencies.FirstOrDefault();
            if (top is not null)
            {
                insights.Add(new DataInsight(
                    $"category-{column.Index}",
                    $"{column.Name}: most common value",
                    $"'{top.Value}' appears {top.Count:N0} time(s), the most frequent value in this column.",
                    DataInsightCategory.Distribution,
                    [column.Name],
                    new Dictionary<string, string> { ["value"] = top.Value, ["count"] = top.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
            }
        }

        var remainingPairs = options.MaximumAnalysisPairs;
        AddDateTrends(dataset, profile, insights, cancellationToken, ref remainingPairs);
        AddCorrelations(dataset, profile, insights, cancellationToken, ref remainingPairs);
        return insights;
    }

    private static void AddOutlierInsight(Dataset dataset, ColumnProfile profile, List<DataInsight> insights, CancellationToken cancellationToken)
    {
        var numericValues = new List<double>();
        foreach (var row in dataset.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DatasetValueParser.TryNumber(row[profile.Index], out var number))
            {
                numericValues.Add(number);
            }
        }

        var values = numericValues.Order().ToArray();
        if (values.Length < 4)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var lower = Quantile(values, 0.25) - 1.5 * (Quantile(values, 0.75) - Quantile(values, 0.25));
        var upper = Quantile(values, 0.75) + 1.5 * (Quantile(values, 0.75) - Quantile(values, 0.25));
        var count = values.Count(value => value < lower || value > upper);
        if (count > 0)
        {
            insights.Add(new DataInsight(
                $"outliers-{profile.Index}",
                $"{profile.Name}: potential outliers",
                $"{count:N0} value(s) lie outside the 1.5×IQR range. This rule flags values for review; it does not determine whether they are errors.",
                DataInsightCategory.Outlier,
                [profile.Name],
                new Dictionary<string, string>
                {
                    ["lowerFence"] = lower.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["upperFence"] = upper.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["count"] = count.ToString(System.Globalization.CultureInfo.InvariantCulture)
                }));
        }
    }

    private static void AddDateTrends(
        Dataset dataset,
        DatasetProfile profile,
        List<DataInsight> insights,
        CancellationToken cancellationToken,
        ref int remainingPairs)
    {
        foreach (var dateColumn in profile.Columns.Where(column => column.DataType == DatasetColumnType.Date))
        foreach (var numericColumn in profile.Columns.Where(column => column.DataType == DatasetColumnType.Numeric))
        {
            if (remainingPairs == 0)
            {
                return;
            }

            remainingPairs--;
            var observations = new List<(DateTimeOffset Date, double Number)>();
            foreach (var row in dataset.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (DatasetValueParser.TryDate(row[dateColumn.Index], out var date)
                    && DatasetValueParser.TryNumber(row[numericColumn.Index], out var number))
                {
                    observations.Add((date, number));
                }
            }

            if (observations.Count < 4)
            {
                continue;
            }

            observations.Sort((left, right) => left.Date.CompareTo(right.Date));
            var midpoint = observations.Count / 2;
            var early = observations.Take(midpoint).Average(item => item.Number);
            var late = observations.Skip(midpoint).Average(item => item.Number);
            var change = early == 0 ? double.NaN : (late - early) / Math.Abs(early) * 100;
            if (!double.IsFinite(change) || Math.Abs(change) < 10)
            {
                continue;
            }

            var direction = late > early ? "higher" : "lower";
            insights.Add(new DataInsight(
                $"trend-{dateColumn.Index}-{numericColumn.Index}",
                $"{numericColumn.Name}: values differ across time",
                $"The later half averages {change:+0.0;-0.0}% {direction} than the earlier half. This describes the observed values and does not establish a cause.",
                DataInsightCategory.Trend,
                [dateColumn.Name, numericColumn.Name],
                new Dictionary<string, string>
                {
                    ["earlierAverage"] = early.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["laterAverage"] = late.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["changePercent"] = change.ToString("G17", System.Globalization.CultureInfo.InvariantCulture)
                }));
        }
    }

    private static void AddCorrelations(
        Dataset dataset,
        DatasetProfile profile,
        List<DataInsight> insights,
        CancellationToken cancellationToken,
        ref int remainingPairs)
    {
        var numericColumns = profile.Columns.Where(column => column.DataType == DatasetColumnType.Numeric).ToArray();
        for (var leftIndex = 0; leftIndex < numericColumns.Length; leftIndex++)
        for (var rightIndex = leftIndex + 1; rightIndex < numericColumns.Length; rightIndex++)
        {
            if (remainingPairs == 0)
            {
                return;
            }

            remainingPairs--;
            cancellationToken.ThrowIfCancellationRequested();
            var left = numericColumns[leftIndex];
            var right = numericColumns[rightIndex];
            var pairedRows = 0;
            var meanX = 0d;
            var meanY = 0d;
            var covariance = 0d;
            var varianceX = 0d;
            var varianceY = 0d;
            foreach (var row in dataset.Rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!DatasetValueParser.TryNumber(row[left.Index], out var x)
                    || !DatasetValueParser.TryNumber(row[right.Index], out var y))
                {
                    continue;
                }

                pairedRows++;
                var deltaX = x - meanX;
                var deltaY = y - meanY;
                meanX += deltaX / pairedRows;
                meanY += deltaY / pairedRows;
                varianceX += deltaX * (x - meanX);
                varianceY += deltaY * (y - meanY);
                covariance += deltaX * (y - meanY);
            }

            if (pairedRows < 3)
            {
                continue;
            }

            var denominator = Math.Sqrt(varianceX * varianceY);
            if (denominator == 0)
            {
                continue;
            }

            var correlation = covariance / denominator;
            if (Math.Abs(correlation) < 0.7)
            {
                continue;
            }

            insights.Add(new DataInsight(
                $"correlation-{left.Index}-{right.Index}",
                $"{left.Name} and {right.Name} move together",
                $"The observed Pearson correlation is {correlation:0.00} across {pairedRows:N0} paired rows. Correlation does not imply causation.",
                DataInsightCategory.Correlation,
                [left.Name, right.Name],
                new Dictionary<string, string>
                {
                    ["pearsonCorrelation"] = correlation.ToString("G17", System.Globalization.CultureInfo.InvariantCulture),
                    ["pairedRows"] = pairedRows.ToString(System.Globalization.CultureInfo.InvariantCulture)
                }));
        }
    }

    private static double Quantile(IReadOnlyList<double> sorted, double quantile)
    {
        var position = (sorted.Count - 1) * quantile;
        var lower = (int)Math.Floor(position);
        var fraction = position - lower;
        return lower + 1 < sorted.Count
            ? sorted[lower] + (sorted[lower + 1] - sorted[lower]) * fraction
            : sorted[lower];
    }
}
