using Portfolio.Domain.DataToInsight;

namespace Portfolio.Application.DataToInsight.Contracts;

public sealed record DatasetPreview(
    Guid Id,
    Guid WorkspaceId,
    string FileName,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    int TotalRows,
    int TotalColumns,
    IReadOnlyList<DatasetColumn> Columns,
    IReadOnlyList<IReadOnlyList<string?>> Rows);
