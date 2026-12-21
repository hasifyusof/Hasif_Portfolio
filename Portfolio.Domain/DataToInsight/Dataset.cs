namespace Portfolio.Domain.DataToInsight;

public sealed record Dataset(
    Guid Id,
    Guid WorkspaceId,
    string FileName,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    long SizeInBytes,
    IReadOnlyList<DatasetColumn> Columns,
    IReadOnlyList<IReadOnlyList<string?>> Rows)
{
    public DatasetProfile? Profile { get; init; }
}

public sealed record DatasetColumn(int Index, string Name);
