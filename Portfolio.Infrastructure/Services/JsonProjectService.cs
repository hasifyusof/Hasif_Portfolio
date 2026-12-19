using System.Reflection;
using System.Text.Json;
using Portfolio.Domain.Models;
using Portfolio.Domain.Services;

namespace Portfolio.Infrastructure.Services;

public sealed class JsonProjectService : IProjectService
{
    private const string ResourceName = "Portfolio.Infrastructure.Data.projects.json";
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new FileNotFoundException($"The embedded project data resource '{ResourceName}' was not found.");

        var projects = await JsonSerializer.DeserializeAsync<List<Project>>(
            stream,
            SerializerOptions,
            cancellationToken);

        return projects ?? throw new InvalidDataException("The embedded project data was empty or invalid.");
    }

    public async Task<Project?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        var projects = await GetAllAsync(cancellationToken);
        return projects.FirstOrDefault(project => string.Equals(project.Id, id, StringComparison.OrdinalIgnoreCase));
    }
}
