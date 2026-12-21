using FluentAssertions;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Profiling;

namespace Portfolio.Tests;

[TestClass]
public sealed class DataProfilerTests
{
    [TestMethod]
    public void Profile_ReportsCountsMissingValuesDuplicatesAndColumnStatistics()
    {
        var dataset = CreateDataset();

        var profile = new DataProfiler().Profile(dataset);

        profile.TotalRows.Should().Be(4);
        profile.TotalColumns.Should().Be(3);
        profile.DuplicateRows.Should().Be(1);
        var amount = profile.Columns[0];
        amount.DataType.Should().Be(DatasetColumnType.Numeric);
        amount.MissingValues.Should().Be(1);
        amount.MissingPercentage.Should().Be(25);
        amount.UniqueValues.Should().Be(2);
        amount.Minimum.Should().Be(2);
        amount.Maximum.Should().Be(4);
        amount.Mean.Should().BeApproximately(10d / 3, 0.0001);
        amount.Median.Should().Be(4);
        amount.StandardDeviation.Should().BeApproximately(Math.Sqrt(8d / 9), 0.0001);
        profile.Columns[1].Frequencies.Should().Contain(new CategoryFrequency("B", 2));
        profile.Columns[2].DataType.Should().Be(DatasetColumnType.Date);
        profile.Columns[2].EarliestDate.Should().Be(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
    }

    [TestMethod]
    public void Profile_HandlesEmptyRowsAndMixedValuesWithoutNumericStatistics()
    {
        var dataset = new Dataset(Guid.NewGuid(), Guid.NewGuid(), "empty.csv", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(1), 0, [new DatasetColumn(0, "Value")], []);

        var profile = new DataProfiler().Profile(dataset);

        profile.TotalRows.Should().Be(0);
        profile.Columns[0].DataType.Should().Be(DatasetColumnType.Empty);
        profile.Columns[0].Mean.Should().BeNull();
        profile.DuplicateRows.Should().Be(0);
    }

    [TestMethod]
    public void Profile_MarksParseableAndUnparseableValuesAsMixed()
    {
        var dataset = new Dataset(Guid.NewGuid(), Guid.NewGuid(), "mixed.csv", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(1), 16, [new DatasetColumn(0, "Value")],
            new IReadOnlyList<string?>[] { new string?[] { "12" }, new string?[] { "unknown" } });

        var column = new DataProfiler().Profile(dataset).Columns[0];

        column.DataType.Should().Be(DatasetColumnType.Mixed);
        column.Frequencies.Should().Contain(new CategoryFrequency("unknown", 1));
    }

    private static Dataset CreateDataset()
    {
        var rows = new IReadOnlyList<string?>[]
        {
            new string?[] { "2", "A", "2026-01-01" },
            new string?[] { "4", "B", "2026-01-02" },
            new string?[] { null, "A", "2026-01-03" },
            new string?[] { "4", "B", "2026-01-02" }
        };
        return new Dataset(Guid.NewGuid(), Guid.NewGuid(), "profile.csv", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(1), 50,
            [new DatasetColumn(0, "Amount"), new DatasetColumn(1, "Group"), new DatasetColumn(2, "Date")], rows);
    }
}
