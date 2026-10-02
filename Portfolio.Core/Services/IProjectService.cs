using Portfolio.Core.Models;

namespace Portfolio.Core.Services;

public interface IProjectService
{
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Project?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
}
