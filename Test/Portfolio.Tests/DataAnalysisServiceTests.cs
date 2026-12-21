using FluentAssertions;
using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Analytics;
using Portfolio.Infrastructure.DataToInsight.Profiling;

namespace Portfolio.Tests;

[TestClass]
public sealed class DataAnalysisServiceTests
{
    [TestMethod]
    public void Analyze_ReportsNumericRangesOutliersAndCorrelationWithSupportingValues()
    {
        var dataset = CreateDataset(
            [new DatasetColumn(0, "X"), new DatasetColumn(1, "Y")],
            [new string?[] { "1", "2" }, new string?[] { "2", "4" }, new string?[] { "3", "6" }, new string?[] { "4", "8" }, new string?[] { "100", "200" }]);
        var profile = new DataProfiler().Profile(dataset);

        var insights = new DataAnalysisService(new DataInsightOptions()).Analyze(dataset, profile);

        insights.Should().Contain(item => item.Id == "range-0" && item.SupportingValues["maximum"] == "100");
        insights.Should().Contain(item => item.Id == "outliers-0");
        insights.Should().Contain(item => item.Id == "correlation-0-1" && item.Description.Contains("does not imply causation", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Analyze_ReportsDateTrendAndMissingDataWithoutCausalClaims()
    {
        var dataset = CreateDataset(
            [new DatasetColumn(0, "Date"), new DatasetColumn(1, "Sales")],
            [
                new string?[] { "2026-01-01", "10" }, new string?[] { "2026-01-02", "10" },
                new string?[] { "2026-01-03", "10" }, new string?[] { "2026-01-04", "20" },
                new string?[] { "2026-01-05", "20" }, new string?[] { "2026-01-06", null }
            ]);
        var profile = new DataProfiler().Profile(dataset);

        var insights = new DataAnalysisService(new DataInsightOptions()).Analyze(dataset, profile);

        insights.Should().Contain(item => item.Id == "missing-values");
        insights.Should().Contain(item => item.Category == DataInsightCategory.Trend
            && item.Columns.SequenceEqual(new[] { "Date", "Sales" })
            && item.Description.Contains("does not establish a cause", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Analyze_EmptyDatasetReturnsNoUnsupportedFindings()
    {
        var dataset = CreateDataset([new DatasetColumn(0, "Value")], []);

        var insights = new DataAnalysisService(new DataInsightOptions()).Analyze(dataset, new DataProfiler().Profile(dataset));

        insights.Should().BeEmpty();
    }

    [TestMethod]
    public void Analyze_RespectsConfiguredPairwiseWorkLimit()
    {
        var dataset = CreateDataset(
            [new DatasetColumn(0, "A"), new DatasetColumn(1, "B"), new DatasetColumn(2, "C")],
            [new string?[] { "1", "2", "3" }, new string?[] { "2", "4", "6" }, new string?[] { "3", "6", "9" }]);
        var options = new DataInsightOptions { MaximumAnalysisPairs = 1 };

        var insights = new DataAnalysisService(options).Analyze(dataset, new DataProfiler().Profile(dataset));

        insights.Where(item => item.Category == DataInsightCategory.Correlation).Should().ContainSingle();
    }

    private static Dataset CreateDataset(IReadOnlyList<DatasetColumn> columns, IReadOnlyList<IReadOnlyList<string?>> rows) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "analysis.csv", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(1), 100, columns, rows);
}
