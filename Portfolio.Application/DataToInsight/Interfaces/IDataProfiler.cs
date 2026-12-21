using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Interfaces;

public interface IDataProfiler
{
    DatasetProfile Profile(Dataset dataset, CancellationToken cancellationToken = default);
}
