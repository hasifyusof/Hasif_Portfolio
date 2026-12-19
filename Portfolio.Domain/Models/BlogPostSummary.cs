namespace Portfolio.Domain.Models;

public record BlogPostSummary
{
    public string Slug { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public DateOnly PublishedOn { get; init; }
}
