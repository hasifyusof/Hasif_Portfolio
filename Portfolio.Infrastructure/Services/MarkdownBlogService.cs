using System.Reflection;
using System.Text.Json;
using Portfolio.Domain.Models;
using Portfolio.Domain.Services;

namespace Portfolio.Infrastructure.Services;

public sealed class MarkdownBlogService : IBlogService
{
    private const string MetadataResourceName = "Portfolio.Infrastructure.Data.blog-posts.json";
    private const string MarkdownResourcePrefix = "Portfolio.Infrastructure.Data.Blog.";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly MarkdownHtmlRenderer _markdownHtmlRenderer;

    public MarkdownBlogService(MarkdownHtmlRenderer markdownHtmlRenderer)
    {
        ArgumentNullException.ThrowIfNull(markdownHtmlRenderer);
        _markdownHtmlRenderer = markdownHtmlRenderer;
    }

    public async Task<IReadOnlyList<BlogPostSummary>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var posts = await ReadMetadataAsync(cancellationToken);
        return posts
            .OrderByDescending(post => post.PublishedOn)
            .Select(ToSummary)
            .ToArray();
    }

    public async Task<BlogPost?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        if (!IsValidSlug(slug))
        {
            return null;
        }

        var metadata = await ReadMetadataAsync(cancellationToken);
        var post = metadata.FirstOrDefault(post =>
            string.Equals(post.Slug, slug, StringComparison.OrdinalIgnoreCase));

        if (post is null)
        {
            return null;
        }

        var resourceName = $"{MarkdownResourcePrefix}{post.Slug}.md";
        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"The embedded blog post resource '{resourceName}' was not found.");
        using var reader = new StreamReader(stream);
        var markdown = await reader.ReadToEndAsync(cancellationToken);

        return new BlogPost
        {
            Slug = post.Slug,
            Title = post.Title,
            Summary = post.Summary,
            PublishedOn = post.PublishedOn,
            SanitizedHtml = _markdownHtmlRenderer.Render(markdown)
        };
    }

    private static async Task<IReadOnlyList<BlogPostMetadata>> ReadMetadataAsync(CancellationToken cancellationToken)
    {
        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(MetadataResourceName)
            ?? throw new FileNotFoundException($"The embedded blog metadata resource '{MetadataResourceName}' was not found.");

        var posts = await JsonSerializer.DeserializeAsync<List<BlogPostMetadata>>(
            stream,
            SerializerOptions,
            cancellationToken);

        if (posts is null)
        {
            throw new InvalidDataException("The embedded blog metadata was empty or invalid.");
        }

        ValidateMetadata(posts);
        return posts;
    }

    private static void ValidateMetadata(IReadOnlyList<BlogPostMetadata> posts)
    {
        var slugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var post in posts)
        {
            if (!IsValidSlug(post.Slug)
                || string.IsNullOrWhiteSpace(post.Title)
                || string.IsNullOrWhiteSpace(post.Summary)
                || post.PublishedOn == default
                || !slugs.Add(post.Slug))
            {
                throw new InvalidDataException("The embedded blog metadata contains an invalid or duplicate post entry.");
            }
        }
    }

    private static bool IsValidSlug(string slug) =>
        slug.Length > 0
        && slug[0] != '-'
        && slug[^1] != '-'
        && !slug.Contains("--", StringComparison.Ordinal)
        && slug.All(character => character is >= 'a' and <= 'z' or >= '0' and <= '9' or '-');

    private static BlogPostSummary ToSummary(BlogPostMetadata post) => new()
    {
        Slug = post.Slug,
        Title = post.Title,
        Summary = post.Summary,
        PublishedOn = post.PublishedOn
    };

    private sealed record BlogPostMetadata
    {
        public string Slug { get; init; } = string.Empty;

        public string Title { get; init; } = string.Empty;

        public string Summary { get; init; } = string.Empty;

        public DateOnly PublishedOn { get; init; }
    }
}
