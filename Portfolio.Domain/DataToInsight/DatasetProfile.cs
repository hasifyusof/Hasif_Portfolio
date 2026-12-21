namespace Portfolio.Domain.DataToInsight;

public sealed record DatasetProfile(
    int TotalRows,
    int TotalColumns,
    int DuplicateRows,
    IReadOnlyList<ColumnProfile> Columns);

public sealed record ColumnProfile(
    int Index,
    string Name,
    DatasetColumnType DataType,
    int MissingValues,
    double MissingPercentage,
    int UniqueValues,
    double? Minimum,
    double? Maximum,
    double? Mean,
    double? Median,
    double? StandardDeviation,
    DateTimeOffset? EarliestDate,
    DateTimeOffset? LatestDate,
    IReadOnlyList<CategoryFrequency> Frequencies);

public sealed record CategoryFrequency(string Value, int Count);
