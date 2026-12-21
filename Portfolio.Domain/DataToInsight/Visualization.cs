namespace Portfolio.Domain.DataToInsight;

public enum VisualizationType
{
    Bar,
    Line,
    Histogram,
    Scatter,
    Doughnut
}

public sealed record VisualizationConfiguration(
    VisualizationType Type,
    string? XColumn,
    string? YColumn,
    string? GroupColumn,
    string Title);

public sealed record VisualizationResult(
    VisualizationConfiguration Configuration,
    string XAxisLabel,
    string YAxisLabel,
    IReadOnlyList<VisualizationPoint> Points);

public sealed record VisualizationPoint(string Label, double Value, string? Group = null);
