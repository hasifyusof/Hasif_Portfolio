using System.Collections.Concurrent;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;

namespace Portfolio.Infrastructure.PdfToolkit;

public sealed class InMemoryPdfOperationJobStore : IPdfOperationJobStore, IDisposable
{
    private readonly ConcurrentDictionary<Guid, PdfOperationJob> _jobs = new();
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _cleanupTimer;

    public InMemoryPdfOperationJobStore(PdfToolkitOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.InMemoryRetention < TimeSpan.FromSeconds(1))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "In-memory retention must be at least one second.");
        }

        _timeProvider = timeProvider ?? TimeProvider.System;
        var cleanupInterval = TimeSpan.FromTicks(Math.Min(
            options.InMemoryRetention.Ticks / 2,
            TimeSpan.FromMinutes(1).Ticks));
        _cleanupTimer = _timeProvider.CreateTimer(
            static state =>
            {
                if (state is not InMemoryPdfOperationJobStore store)
                {
                    throw new InvalidOperationException("The operation cleanup timer has invalid state.");
                }

                store.RemoveExpiredJobs();
            },
            this,
            cleanupInterval,
            cleanupInterval);
        _options = options;
    }

    private readonly PdfToolkitOptions _options;

    public Task<PdfOperationJob> CreateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RemoveExpiredJobs();
        var now = _timeProvider.GetUtcNow();
        var job = new PdfOperationJob(
            id,
            PdfOperationJobStatus.Queued,
            Array.Empty<Portfolio.Domain.PdfToolkit.PdfDocument>(),
            null,
            now,
            now,
            now.Add(_options.InMemoryRetention));
        if (!_jobs.TryAdd(id, job))
        {
            throw new InvalidOperationException("The operation job identifier already exists.");
        }

        return Task.FromResult(job);
    }

    public Task<PdfOperationJob?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_jobs.TryGetValue(id, out var job))
        {
            return Task.FromResult<PdfOperationJob?>(null);
        }

        if (job.ExpiresAt <= _timeProvider.GetUtcNow())
        {
            _jobs.TryRemove(id, out _);
            return Task.FromResult<PdfOperationJob?>(null);
        }

        return Task.FromResult<PdfOperationJob?>(job);
    }

    private void RemoveExpiredJobs()
    {
        var now = _timeProvider.GetUtcNow();
        foreach (var (id, job) in _jobs)
        {
            if (job.ExpiresAt <= now)
            {
                _jobs.TryRemove(id, out _);
            }
        }
    }

    public void Dispose() => _cleanupTimer.Dispose();

    public async Task<PdfOperationJob> UpdateAsync(
        Guid id,
        PdfOperationJobStatus status,
        IReadOnlyList<Portfolio.Domain.PdfToolkit.PdfDocument>? results = null,
        string? errorCode = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existing = await GetAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("The operation job was not found or has expired.");
        var updated = existing with
        {
            Status = status,
            Results = results ?? existing.Results,
            ErrorCode = errorCode,
            UpdatedAt = _timeProvider.GetUtcNow()
        };
        if (!_jobs.TryUpdate(id, updated, existing))
        {
            throw new InvalidOperationException("The operation job changed while it was being updated.");
        }

        return updated;
    }
}
