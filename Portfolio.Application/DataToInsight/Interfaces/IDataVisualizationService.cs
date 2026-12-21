using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Interfaces;

public interface IDataVisualizationService
{
    IReadOnlyList<VisualizationConfiguration> Recommend(Dataset dataset, DatasetProfile profile);

    VisualizationResult Generate(Dataset dataset, VisualizationConfiguration configuration, CancellationToken cancellationToken = default);
}
