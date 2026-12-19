namespace Portfolio.Domain.Models;

public sealed record Project
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public IReadOnlyList<string> Technologies { get; init; } = Array.Empty<string>();

    public string? ProjectUrl { get; init; }

    public string? SourceUrl { get; init; }
}
