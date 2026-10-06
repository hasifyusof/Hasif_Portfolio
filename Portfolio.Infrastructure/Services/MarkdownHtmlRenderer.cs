using Ganss.Xss;
using Markdig;

namespace Portfolio.Infrastructure.Services;

public sealed class MarkdownHtmlRenderer
{
    private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public string Render(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var html = Markdown.ToHtml(markdown, MarkdownPipeline);
        return new HtmlSanitizer().Sanitize(html);
    }
}
