namespace Portfolio.Core.Models;

public sealed record BlogPost : BlogPostSummary
{
    public string SanitizedHtml { get; init; } = string.Empty;
}
