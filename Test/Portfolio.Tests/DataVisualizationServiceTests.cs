using FluentAssertions;
using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Profiling;
using Portfolio.Infrastructure.DataToInsight.Visualization;

namespace Portfolio.Tests;

[TestClass]
public sealed class DataVisualizationServiceTests
{
    private readonly DataVisualizationService _service = new(new DataInsightOptions());

    [TestMethod]
    public void Recommend_CreatesLineBarHistogramAndScatterOptionsForSuitableColumns()
    {
        var dataset = CreateDataset(
            [new DatasetColumn(0, "Date"), new DatasetColumn(1, "Category"), new DatasetColumn(2, "Sales"), new DatasetColumn(3, "Profit")],
            [new string?[] { "2026-01-01", "A", "10", "20" }, new string?[] { "2026-01-02", "B", "15", "30" }]);
        var profile = new DataProfiler().Profile(dataset);

        var recommendations = _service.Recommend(dataset, profile);

        recommendations.Should().Contain(item => item.Type == VisualizationType.Line && item.XColumn == "Date" && item.YColumn == "Sales");
        recommendations.Should().Contain(item => item.Type == VisualizationType.Bar && item.XColumn == "Category" && item.YColumn == "Sales");
        recommendations.Should().Contain(item => item.Type == VisualizationType.Histogram && item.YColumn == "Sales");
        recommendations.Should().Contain(item => item.Type == VisualizationType.Scatter);
    }

    [TestMethod]
    public void Generate_BarChartAggregatesNumericalValuesByCategory()
    {
        var dataset = CreateDataset(
            [new DatasetColumn(0, "Category"), new DatasetColumn(1, "Sales")],
            [new string?[] { "A", "10" }, new string?[] { "A", "20" }, new string?[] { "B", "5" }]);

        var result = _service.Generate(dataset, new VisualizationConfiguration(VisualizationType.Bar, "Category", "Sales", null, "Sales by category"));

        result.Points.Should().Contain(new VisualizationPoint("A", 15));
        result.Points.Should().Contain(new VisualizationPoint("B", 5));
    }

    [TestMethod]
    public void Generate_RejectsUnsuitableChartColumnsAndAcceptsEmptyHistogramResultSafely()
    {
        var mixedDataset = CreateDataset(
            [new DatasetColumn(0, "Category"), new DatasetColumn(1, "Sales")],
            [new string?[] { "A", "10" }, new string?[] { "B", "20" }]);
        var invalid = () => _service.Generate(mixedDataset,
            new VisualizationConfiguration(VisualizationType.Line, "Category", "Sales", null, "Invalid"));

        invalid.Should().Throw<DataInsightException>().Where(exception => exception.Code == "invalid_chart_config");

        var noValues = CreateDataset([new DatasetColumn(0, "Sales")], []);
        var empty = () => _service.Generate(noValues,
            new VisualizationConfiguration(VisualizationType.Histogram, null, "Sales", null, "Empty"));
        empty.Should().Throw<DataInsightException>().Where(exception => exception.Code == "invalid_chart_config");
    }

    private static Dataset CreateDataset(IReadOnlyList<DatasetColumn> columns, IReadOnlyList<IReadOnlyList<string?>> rows) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "charts.csv", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(1), 100, columns, rows);
}
