using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Interfaces;

public interface IDataAnalysisService
{
    IReadOnlyList<DataInsight> Analyze(Dataset dataset, DatasetProfile profile, CancellationToken cancellationToken = default);
}
