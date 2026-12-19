using System.Collections.Concurrent;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Domain.PdfToolkit;

namespace Portfolio.Infrastructure.PdfToolkit;

public sealed class InMemoryPdfStore : IPdfDocumentStore, IDisposable
{
    private readonly ConcurrentDictionary<Guid, StoredPdfDocument> _documents = new();
    private readonly PdfToolkitOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _cleanupTimer;
    private long _storedBytes;

    public InMemoryPdfStore(PdfToolkitOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.MaximumFileSizeBytes <= 0 || options.MaximumInMemoryBytes < options.MaximumFileSizeBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "The configured in-memory limit must be at least the positive per-file limit.");
        }

        if (options.InMemoryRetention < TimeSpan.FromSeconds(1))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "In-memory retention must be at least one second.");
        }

        _options = options;
        _timeProvider = timeProvider ?? TimeProvider.System;
        var cleanupInterval = TimeSpan.FromTicks(Math.Min(
            _options.InMemoryRetention.Ticks / 2,
            TimeSpan.FromMinutes(1).Ticks));
        _cleanupTimer = _timeProvider.CreateTimer(
            static state =>
            {
                if (state is not InMemoryPdfStore store)
                {
                    throw new InvalidOperationException("The PDF cleanup timer has invalid state.");
                }

                store.RemoveExpiredDocuments(store._timeProvider.GetUtcNow());
            },
            this,
            cleanupInterval,
            cleanupInterval);
    }

    public Task<StoredPdfDocument> SaveAsync(
        string fileName,
        ReadOnlyMemory<byte> contents,
        int pageCount,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        if (contents.IsEmpty)
        {
            throw new PdfOperationException("empty_document", "The PDF document is empty.");
        }

        if (contents.Length > _options.MaximumFileSizeBytes)
        {
            throw new PdfOperationException("file_too_large", "The PDF exceeds the configured file size limit.");
        }

        if (pageCount < 1)
        {
            throw new PdfOperationException("invalid_page_count", "A PDF document must contain at least one page.");
        }

        var now = _timeProvider.GetUtcNow();
        RemoveExpiredDocuments(now);
        ReserveMemory(contents.Length);
        try
        {
            var document = new PdfDocument(
                Guid.NewGuid(),
                Path.GetFileName(fileName),
                contents.Length,
                pageCount,
                now,
                now.Add(_options.InMemoryRetention));
            var storedDocument = new StoredPdfDocument(document, contents.ToArray());
            if (!_documents.TryAdd(document.Id, storedDocument))
            {
                throw new InvalidOperationException("The generated PDF document identifier already exists.");
            }

            return Task.FromResult(storedDocument);
        }
        catch
        {
            Interlocked.Add(ref _storedBytes, -contents.Length);
            throw;
        }
    }

    public Task<StoredPdfDocument?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = _timeProvider.GetUtcNow();

        if (!_documents.TryGetValue(id, out var document))
        {
            return Task.FromResult<StoredPdfDocument?>(null);
        }

        if (document.Document.ExpiresAt <= now)
        {
            TryRemove(id);
            return Task.FromResult<StoredPdfDocument?>(null);
        }

        return Task.FromResult<StoredPdfDocument?>(document with { Contents = document.Contents.ToArray() });
    }

    public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(TryRemove(id));
    }

    private void ReserveMemory(int bytes)
    {
        while (true)
        {
            var current = Interlocked.Read(ref _storedBytes);
            if (current > _options.MaximumInMemoryBytes - bytes)
            {
                throw new PdfOperationException("memory_limit_exceeded", "The temporary PDF storage capacity is full. Remove documents or retry after expired files are cleaned up.");
            }

            if (Interlocked.CompareExchange(ref _storedBytes, current + bytes, current) == current)
            {
                return;
            }
        }
    }

    private bool TryRemove(Guid id)
    {
        if (!_documents.TryRemove(id, out var document))
        {
            return false;
        }

        Interlocked.Add(ref _storedBytes, -document.Document.SizeInBytes);
        return true;
    }

    private void RemoveExpiredDocuments(DateTimeOffset now)
    {
        foreach (var (id, document) in _documents)
        {
            if (document.Document.ExpiresAt <= now)
            {
                TryRemove(id);
            }
        }
    }

    public void Dispose() => _cleanupTimer.Dispose();
}
