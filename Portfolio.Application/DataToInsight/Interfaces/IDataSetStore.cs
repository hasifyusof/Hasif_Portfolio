using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Interfaces;

public interface IDataSetStore
{
    Task<Dataset> SaveAsync(Dataset dataset, CancellationToken cancellationToken = default);

    Task<Dataset?> GetAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);
}
