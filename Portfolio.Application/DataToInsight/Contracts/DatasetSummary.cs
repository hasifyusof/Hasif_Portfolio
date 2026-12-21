using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Contracts;

public sealed record DatasetSummary(
    Guid Id,
    Guid WorkspaceId,
    string FileName,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    long SizeInBytes,
    int TotalRows,
    int TotalColumns,
    IReadOnlyList<DatasetColumn> Columns);
