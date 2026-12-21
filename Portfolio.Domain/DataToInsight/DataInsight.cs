namespace Portfolio.Domain.DataToInsight;

public enum DataInsightCategory
{
    DataQuality,
    Summary,
    Distribution,
    Trend,
    Outlier,
    Correlation,
    Comparison
}

public sealed record DataInsight(
    string Id,
    string Title,
    string Description,
    DataInsightCategory Category,
    IReadOnlyList<string> Columns,
    IReadOnlyDictionary<string, string> SupportingValues);
