using Portfolio.Domain.Models;

namespace Portfolio.Domain.Services;

public interface IProjectService
{
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Project?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
}
