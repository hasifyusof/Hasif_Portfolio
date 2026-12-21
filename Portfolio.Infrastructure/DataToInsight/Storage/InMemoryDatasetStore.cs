using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;

namespace Portfolio.Infrastructure.DataToInsight.Storage;

public sealed class InMemoryDatasetStore : IDataSetStore, IDisposable
{
    private readonly Dictionary<Guid, StoredDataset> _datasets = [];
    private readonly object _gate = new();
    private readonly DataInsightOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _cleanupTimer;
    private long _storedBytes;

    public InMemoryDatasetStore(DataInsightOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        options.Validate();
        _options = options;
        _timeProvider = timeProvider;
        var interval = TimeSpan.FromTicks(Math.Min(options.InMemoryRetention.Ticks / 2, TimeSpan.FromMinutes(1).Ticks));
        _cleanupTimer = timeProvider.CreateTimer(
            static state =>
            {
                if (state is not InMemoryDatasetStore store)
                {
                    throw new InvalidOperationException("The Data to Insight cleanup timer has invalid state.");
                }

                store.RemoveExpired();
            },
            this,
            interval,
            interval);
    }

    public Task<Dataset> SaveAsync(Dataset dataset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            RemoveExpired(_timeProvider.GetUtcNow());
            if (_datasets.Count >= _options.MaximumDatasets)
            {
                throw new DataInsightException("dataset_limit_exceeded", "The temporary workspace is at its dataset limit. Remove an existing dataset and retry.");
            }

            var estimatedSize = EstimateMemoryUsage(dataset);
            if (estimatedSize > _options.MaximumInMemoryBytes - _storedBytes)
            {
                throw new DataInsightException("memory_limit_exceeded", "Temporary data storage is full. Delete a dataset or retry after expired data is cleaned up.");
            }

            var saved = dataset with
            {
                Columns = dataset.Columns.ToArray(),
                Rows = dataset.Rows.Select(row => (IReadOnlyList<string?>)row.ToArray()).ToArray()
            };
            if (!_datasets.TryAdd(saved.Id, new StoredDataset(saved, estimatedSize)))
            {
                throw new InvalidOperationException("The generated dataset identifier already exists.");
            }

            _storedBytes += estimatedSize;
            return Task.FromResult(saved);
        }
    }

    public Task<Dataset?> GetAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            RemoveExpired(_timeProvider.GetUtcNow());
            return Task.FromResult(_datasets.TryGetValue(datasetId, out var storedDataset) && storedDataset.Value.WorkspaceId == workspaceId
                ? storedDataset.Value
                : null);
        }
    }

    public Task<bool> DeleteAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (!_datasets.TryGetValue(datasetId, out var storedDataset) || storedDataset.Value.WorkspaceId != workspaceId)
            {
                return Task.FromResult(false);
            }

            _datasets.Remove(datasetId);
            _storedBytes -= storedDataset.EstimatedSizeBytes;
            return Task.FromResult(true);
        }
    }

    private void RemoveExpired()
    {
        lock (_gate)
        {
            RemoveExpired(_timeProvider.GetUtcNow());
        }
    }

    private void RemoveExpired(DateTimeOffset now)
    {
        foreach (var (id, storedDataset) in _datasets.Where(pair => pair.Value.Value.ExpiresAt <= now).ToArray())
        {
            _datasets.Remove(id);
            _storedBytes -= storedDataset.EstimatedSizeBytes;
        }
    }

    private static long EstimateMemoryUsage(Dataset dataset)
    {
        var estimatedBytes = checked(dataset.SizeInBytes + dataset.Columns.Count * 64L + dataset.Rows.Count * 64L
            + (long)dataset.Rows.Count * dataset.Columns.Count * 48L);
        foreach (var row in dataset.Rows)
        foreach (var value in row)
        {
            estimatedBytes = checked(estimatedBytes + (value?.Length ?? 0) * 2L);
        }

        if (dataset.Profile is not null)
        {
            foreach (var column in dataset.Profile.Columns)
            {
                estimatedBytes = checked(estimatedBytes + 128L + column.Name.Length * 2L
                    + column.Frequencies.Sum(frequency => 64L + frequency.Value.Length * 2L));
            }
        }

        return estimatedBytes;
    }

    private sealed record StoredDataset(Dataset Value, long EstimatedSizeBytes);

    public void Dispose() => _cleanupTimer.Dispose();
}
