using System.Globalization;
using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Profiling;

namespace Portfolio.Infrastructure.DataToInsight.Visualization;

public sealed class DataVisualizationService(DataInsightOptions options) : IDataVisualizationService
{
    public IReadOnlyList<VisualizationConfiguration> Recommend(Dataset dataset, DatasetProfile profile)
    {
        var recommendations = new List<VisualizationConfiguration>();
        var dates = profile.Columns.Where(column => column.DataType == DatasetColumnType.Date).ToArray();
        var categories = profile.Columns.Where(column => column.DataType is DatasetColumnType.Categorical or DatasetColumnType.Mixed).ToArray();
        var numbers = profile.Columns.Where(column => column.DataType == DatasetColumnType.Numeric).ToArray();

        foreach (var date in dates)
        foreach (var number in numbers)
        {
            recommendations.Add(new VisualizationConfiguration(VisualizationType.Line, date.Name, number.Name, null, $"{number.Name} over time"));
        }

        foreach (var category in categories)
        foreach (var number in numbers)
        {
            recommendations.Add(new VisualizationConfiguration(VisualizationType.Bar, category.Name, number.Name, null, $"{number.Name} by {category.Name}"));
        }

        if (categories.Length > 0)
        {
            recommendations.Add(new VisualizationConfiguration(VisualizationType.Doughnut, categories[0].Name, null, null, $"Distribution of {categories[0].Name}"));
        }

        foreach (var number in numbers)
        {
            recommendations.Add(new VisualizationConfiguration(VisualizationType.Histogram, null, number.Name, null, $"Distribution of {number.Name}"));
        }

        if (numbers.Length > 1)
        {
            recommendations.Add(new VisualizationConfiguration(VisualizationType.Scatter, numbers[0].Name, numbers[1].Name, null, $"{numbers[0].Name} vs {numbers[1].Name}"));
        }

        return recommendations.Take(8).ToArray();
    }

    public VisualizationResult Generate(Dataset dataset, VisualizationConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        ArgumentNullException.ThrowIfNull(configuration);
        var x = FindColumn(dataset, configuration.XColumn, required: configuration.Type is VisualizationType.Bar or VisualizationType.Line or VisualizationType.Scatter or VisualizationType.Doughnut);
        var y = FindColumn(dataset, configuration.YColumn, required: configuration.Type is VisualizationType.Line or VisualizationType.Histogram or VisualizationType.Scatter);
        var group = FindColumn(dataset, configuration.GroupColumn, required: false);
        ValidateConfiguration(dataset, configuration.Type, x, y);
        var points = configuration.Type switch
        {
            VisualizationType.Bar => BuildCategoryPoints(dataset, x ?? throw InvalidConfiguration(), y, group, mean: true, cancellationToken),
            VisualizationType.Doughnut => BuildCategoryPoints(dataset, x ?? throw InvalidConfiguration(), y, group, mean: false, cancellationToken),
            VisualizationType.Line => BuildLinePoints(dataset, x ?? throw InvalidConfiguration(), y ?? throw InvalidConfiguration(), group, cancellationToken),
            VisualizationType.Histogram => BuildHistogramPoints(dataset, y ?? throw InvalidConfiguration(), cancellationToken),
            VisualizationType.Scatter => BuildScatterPoints(dataset, x ?? throw InvalidConfiguration(), y ?? throw InvalidConfiguration(), group, cancellationToken),
            _ => throw new DataInsightException("invalid_chart_type", "Choose a supported chart type.")
        };

        return new VisualizationResult(
            configuration with { Title = string.IsNullOrWhiteSpace(configuration.Title) ? "Dataset visualization" : configuration.Title.Trim() },
            x?.Name ?? y?.Name ?? "Value",
            configuration.Type is VisualizationType.Doughnut ? "Count" : y?.Name ?? "Count",
            points);
    }

    private IReadOnlyList<VisualizationPoint> BuildCategoryPoints(
        Dataset dataset,
        DatasetColumn x,
        DatasetColumn? y,
        DatasetColumn? group,
        bool mean,
        CancellationToken cancellationToken)
    {
        var aggregates = new Dictionary<(string Label, string? Group), (double Sum, int Count)>();
        foreach (var row in dataset.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var label = row[x.Index] ?? "(Missing)";
            var groupValue = group is null ? null : row[group.Index] ?? "(Missing)";
            var key = (label, groupValue);
            var current = aggregates.GetValueOrDefault(key);
            if (y is null)
            {
                aggregates[key] = (current.Sum + 1, current.Count + 1);
            }
            else if (DatasetValueParser.TryNumber(row[y.Index], out var value))
            {
                aggregates[key] = (current.Sum + value, current.Count + 1);
            }
        }

        return aggregates.OrderByDescending(pair => pair.Value.Sum)
            .ThenBy(pair => pair.Key.Label, StringComparer.Ordinal)
            .Take(Math.Min(options.MaximumChartPoints, 50))
            .Select(pair => new VisualizationPoint(
                pair.Key.Label,
                y is null ? pair.Value.Sum : mean && pair.Value.Count > 0 ? pair.Value.Sum / pair.Value.Count : pair.Value.Sum,
                pair.Key.Group))
            .ToArray();
    }

    private IReadOnlyList<VisualizationPoint> BuildLinePoints(
        Dataset dataset,
        DatasetColumn x,
        DatasetColumn y,
        DatasetColumn? group,
        CancellationToken cancellationToken)
    {
        var values = new List<(DateTimeOffset Date, double Number, string? Group)>();
        foreach (var row in dataset.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DatasetValueParser.TryDate(row[x.Index], out var date)
                && DatasetValueParser.TryNumber(row[y.Index], out var number))
            {
                values.Add((date, number, group is null ? null : row[group.Index] ?? "(Missing)"));
            }
        }

        var sampled = Downsample(values.OrderBy(item => item.Date).ToArray(), options.MaximumChartPoints);
        return sampled.Select(item => new VisualizationPoint(item.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), item.Number, item.Group)).ToArray();
    }

    private IReadOnlyList<VisualizationPoint> BuildHistogramPoints(Dataset dataset, DatasetColumn y, CancellationToken cancellationToken)
    {
        var values = new List<double>();
        foreach (var row in dataset.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DatasetValueParser.TryNumber(row[y.Index], out var number))
            {
                values.Add(number);
            }
        }

        if (values.Count == 0)
        {
            return Array.Empty<VisualizationPoint>();
        }

        var minimum = values.Min();
        var maximum = values.Max();
        var binCount = Math.Min(20, Math.Max(1, (int)Math.Ceiling(Math.Sqrt(values.Count))));
        if (minimum == maximum)
        {
            return [new VisualizationPoint(minimum.ToString("G5", CultureInfo.InvariantCulture), values.Count)];
        }

        var width = (maximum - minimum) / binCount;
        var bins = new int[binCount];
        foreach (var value in values)
        {
            var index = Math.Min((int)((value - minimum) / width), binCount - 1);
            bins[index]++;
        }

        return bins.Select((count, index) => new VisualizationPoint(
            $"{minimum + index * width:G4}–{minimum + (index + 1) * width:G4}", count)).ToArray();
    }

    private IReadOnlyList<VisualizationPoint> BuildScatterPoints(
        Dataset dataset,
        DatasetColumn x,
        DatasetColumn y,
        DatasetColumn? group,
        CancellationToken cancellationToken)
    {
        var values = new List<VisualizationPoint>();
        foreach (var row in dataset.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DatasetValueParser.TryNumber(row[x.Index], out var xValue)
                && DatasetValueParser.TryNumber(row[y.Index], out var yValue))
            {
                values.Add(new VisualizationPoint(xValue.ToString("G5", CultureInfo.InvariantCulture), yValue,
                    group is null ? null : row[group.Index] ?? "(Missing)"));
            }
        }

        var step = Math.Max(1, (int)Math.Ceiling(values.Count / (double)options.MaximumChartPoints));
        return values.Where((_, index) => index % step == 0).Take(options.MaximumChartPoints).ToArray();
    }

    private static IReadOnlyList<T> Downsample<T>(IReadOnlyList<T> values, int limit)
    {
        var step = Math.Max(1, (int)Math.Ceiling(values.Count / (double)limit));
        return values.Where((_, index) => index % step == 0).Take(limit).ToArray();
    }

    private static void ValidateConfiguration(Dataset dataset, VisualizationType type, DatasetColumn? x, DatasetColumn? y)
    {
        if (type is VisualizationType.Line && (x is null || !HasValues(dataset, x, value => DatasetValueParser.TryDate(value, out _)) || y is null || !HasValues(dataset, y, value => DatasetValueParser.TryNumber(value, out _))))
        {
            throw new DataInsightException("invalid_chart_config", "A line chart needs a date column for X and a numeric column for Y.");
        }

        if (type is VisualizationType.Histogram && (y is null || !HasValues(dataset, y, value => DatasetValueParser.TryNumber(value, out _))))
        {
            throw new DataInsightException("invalid_chart_config", "A histogram needs a numeric value column.");
        }

        if (type is VisualizationType.Scatter && (x is null || y is null || !HasValues(dataset, x, value => DatasetValueParser.TryNumber(value, out _)) || !HasValues(dataset, y, value => DatasetValueParser.TryNumber(value, out _))))
        {
            throw new DataInsightException("invalid_chart_config", "A scatter plot needs numeric columns for both axes.");
        }

        if ((type is VisualizationType.Bar or VisualizationType.Doughnut) && y is not null && !HasValues(dataset, y, value => DatasetValueParser.TryNumber(value, out _)))
        {
            throw new DataInsightException("invalid_chart_config", "The selected value column must contain numeric values.");
        }

        if (type is VisualizationType.Doughnut && y is not null
            && dataset.Rows.Any(row => DatasetValueParser.TryNumber(row[y.Index], out var value) && value < 0))
        {
            throw new DataInsightException("invalid_chart_config", "A doughnut chart cannot represent negative values. Choose a non-negative value column or count rows.");
        }
    }

    private static bool HasValues(Dataset dataset, DatasetColumn column, Func<string?, bool> parser)
    {
        var seenValue = false;
        foreach (var row in dataset.Rows)
        {
            var value = row[column.Index];
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            seenValue = true;
            if (!parser(value))
            {
                return false;
            }
        }

        return seenValue;
    }

    private static DatasetColumn? FindColumn(Dataset dataset, string? name, bool required)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            if (required)
            {
                throw InvalidConfiguration();
            }

            return null;
        }

        var column = dataset.Columns.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
        return column ?? throw new DataInsightException("invalid_chart_config", $"The selected column '{name}' does not exist in this dataset.");
    }

    private static DataInsightException InvalidConfiguration() =>
        new("invalid_chart_config", "Select the required chart axis column.");
}
