using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Interfaces;

public interface IDataImportService
{
    Task<(IReadOnlyList<DatasetColumn> Columns, IReadOnlyList<IReadOnlyList<string?>> Rows)> ImportAsync(
        string fileName,
        ReadOnlyMemory<byte> contents,
        CancellationToken cancellationToken = default);
}
