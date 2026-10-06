using Portfolio.Core.Models;

namespace Portfolio.Core.Services;

public interface IBlogService
{
    Task<IReadOnlyList<BlogPostSummary>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<BlogPost?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
}
