namespace Portfolio.Application.DataToInsight;

public sealed class DataInsightOptions
{
    public const string SectionName = "DataToInsight";

    public int MaximumFileSizeBytes { get; set; } = 10 * 1024 * 1024;

    public long MaximumInMemoryBytes { get; set; } = 128 * 1024 * 1024;

    public int MaximumDatasets { get; set; } = 100;

    public int MaximumRows { get; set; } = 50_000;

    public int MaximumColumns { get; set; } = 100;

    public int MaximumCells { get; set; } = 1_000_000;

    public int PreviewRows { get; set; } = 100;

    public int MaximumChartPoints { get; set; } = 2_000;

    public int MaximumAnalysisPairs { get; set; } = 100;

    public TimeSpan InMemoryRetention { get; set; } = TimeSpan.FromMinutes(30);

    public void Validate()
    {
        if (MaximumFileSizeBytes <= 0 || MaximumInMemoryBytes < MaximumFileSizeBytes)
        {
            throw new InvalidOperationException("Data to Insight memory limits must be positive and the total memory limit must be at least the maximum file size.");
        }

        if (MaximumDatasets <= 0 || MaximumRows <= 0 || MaximumColumns <= 0 || MaximumCells <= 0
            || PreviewRows <= 0 || MaximumChartPoints <= 0 || MaximumAnalysisPairs <= 0)
        {
            throw new InvalidOperationException("Data to Insight dataset and presentation limits must be positive.");
        }

        if (InMemoryRetention < TimeSpan.FromSeconds(1))
        {
            throw new InvalidOperationException("Data to Insight retention must be at least one second.");
        }
    }
}
