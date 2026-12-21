using Portfolio.Application.DataToInsight.Contracts;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Interfaces;

public interface IDataInsightService
{
    Task<Dataset> UploadAsync(string fileName, ReadOnlyMemory<byte> contents, Guid? workspaceId, CancellationToken cancellationToken = default);

    Task<Dataset?> GetAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<DatasetPreview?> GetPreviewAsync(Guid workspaceId, Guid datasetId, int? rowLimit = null, CancellationToken cancellationToken = default);

    Task<DatasetProfile?> GetProfileAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DataInsight>?> AnalyzeAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DataInsight>?> GetInsightsAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VisualizationConfiguration>?> GetRecommendationsAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<VisualizationResult?> GenerateVisualizationAsync(Guid workspaceId, Guid datasetId, VisualizationConfiguration configuration, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);
}
