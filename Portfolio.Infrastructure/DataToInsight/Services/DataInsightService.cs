using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Contracts;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Services;

public sealed class DataInsightService(
    IDataSetStore store,
    IDataImportService importer,
    IDataProfiler profiler,
    IDataAnalysisService analysis,
    IDataVisualizationService visualization,
    DataInsightOptions options,
    TimeProvider timeProvider) : IDataInsightService
{
    public async Task<Dataset> UploadAsync(
        string fileName,
        ReadOnlyMemory<byte> contents,
        Guid? workspaceId,
        CancellationToken cancellationToken = default)
    {
        if (contents.IsEmpty)
        {
            throw new DataInsightException("empty_file", "Choose a file that contains data.");
        }

        if (contents.Length > options.MaximumFileSizeBytes)
        {
            throw new DataInsightException("file_too_large", $"Choose a file no larger than {options.MaximumFileSizeBytes / (1024 * 1024)} MB.");
        }

        var (columns, rows) = await importer.ImportAsync(fileName, contents, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var dataset = new Dataset(
            Guid.NewGuid(),
            workspaceId ?? Guid.NewGuid(),
            Path.GetFileName(fileName),
            now,
            now.Add(options.InMemoryRetention),
            contents.Length,
            columns,
            rows);
        return await store.SaveAsync(dataset with { Profile = profiler.Profile(dataset, cancellationToken) }, cancellationToken);
    }

    public Task<Dataset?> GetAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        store.GetAsync(workspaceId, datasetId, cancellationToken);

    public async Task<DatasetPreview?> GetPreviewAsync(
        Guid workspaceId,
        Guid datasetId,
        int? rowLimit = null,
        CancellationToken cancellationToken = default)
    {
        var dataset = await store.GetAsync(workspaceId, datasetId, cancellationToken);
        if (dataset is null)
        {
            return null;
        }

        var take = Math.Clamp(rowLimit ?? options.PreviewRows, 1, options.PreviewRows);
        return new DatasetPreview(
            dataset.Id,
            dataset.WorkspaceId,
            dataset.FileName,
            dataset.CreatedAt,
            dataset.ExpiresAt,
            dataset.Rows.Count,
            dataset.Columns.Count,
            dataset.Columns,
            dataset.Rows.Take(take).ToArray());
    }

    public async Task<DatasetProfile?> GetProfileAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default)
    {
        var dataset = await store.GetAsync(workspaceId, datasetId, cancellationToken);
        return dataset is null ? null : GetProfile(dataset, cancellationToken);
    }

    public async Task<IReadOnlyList<DataInsight>?> AnalyzeAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default)
    {
        var dataset = await store.GetAsync(workspaceId, datasetId, cancellationToken);
        if (dataset is null)
        {
            return null;
        }

        return analysis.Analyze(dataset, GetProfile(dataset, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyList<DataInsight>?> GetInsightsAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        AnalyzeAsync(workspaceId, datasetId, cancellationToken);

    public async Task<IReadOnlyList<VisualizationConfiguration>?> GetRecommendationsAsync(
        Guid workspaceId,
        Guid datasetId,
        CancellationToken cancellationToken = default)
    {
        var dataset = await store.GetAsync(workspaceId, datasetId, cancellationToken);
        return dataset is null ? null : visualization.Recommend(dataset, GetProfile(dataset, cancellationToken));
    }

    public async Task<VisualizationResult?> GenerateVisualizationAsync(
        Guid workspaceId,
        Guid datasetId,
        VisualizationConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var dataset = await store.GetAsync(workspaceId, datasetId, cancellationToken);
        return dataset is null ? null : visualization.Generate(dataset, configuration, cancellationToken);
    }

    public Task<bool> DeleteAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        store.DeleteAsync(workspaceId, datasetId, cancellationToken);

    private DatasetProfile GetProfile(Dataset dataset, CancellationToken cancellationToken) =>
        dataset.Profile ?? profiler.Profile(dataset, cancellationToken);
}
