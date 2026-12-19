using Portfolio.Domain.Models;

namespace Portfolio.Domain.Services;

public interface IBlogService
{
    Task<IReadOnlyList<BlogPostSummary>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<BlogPost?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
}
