using FluentAssertions;
using Portfolio.Infrastructure.Services;

namespace Portfolio.Tests;

[TestClass]
public sealed class MarkdownBlogServiceTests
{
    private readonly MarkdownBlogService _service = new(new MarkdownHtmlRenderer());

    [TestMethod]
    public async Task GetAllAsync_ReturnsPostsInDescendingPublicationOrder()
    {
        var posts = await _service.GetAllAsync();

        posts.Should().HaveCount(2);
        posts[0].Slug.Should().Be("designing-for-resilience");
        posts[1].Slug.Should().Be("safe-markdown-rendering");
    }

    [TestMethod]
    public async Task GetBySlugAsync_ReturnsRenderedArticle()
    {
        var post = await _service.GetBySlugAsync("safe-markdown-rendering");

        post.Should().NotBeNull();
        post!.Title.Should().Be("Safe Markdown rendering in a Blazor application");
        post.SanitizedHtml.Should().Contain("<h2>");
        post.SanitizedHtml.Should().Contain("Sanitize before rendering");
    }

    [TestMethod]
    public async Task GetBySlugAsync_ReturnsNullForUnknownOrInvalidSlug()
    {
        var missingPost = await _service.GetBySlugAsync("unknown-article");
        var invalidSlug = await _service.GetBySlugAsync("../blog-posts");

        missingPost.Should().BeNull();
        invalidSlug.Should().BeNull();
    }

    [TestMethod]
    public async Task GetBySlugAsync_ThrowsForWhitespaceSlug()
    {
        Func<Task> act = () => _service.GetBySlugAsync(" ");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [TestMethod]
    public void MarkdownHtmlRenderer_RemovesUnsafeHtmlAndUrlSchemes()
    {
        var renderer = new MarkdownHtmlRenderer();

        var html = renderer.Render("<script>alert('xss')</script>\n\n[unsafe](javascript:alert%281%29)");

        html.Should().NotContain("<script", because: "script elements must not be rendered");
        html.Should().NotContain("javascript:", because: "unsafe URL schemes must be removed");
    }
}
