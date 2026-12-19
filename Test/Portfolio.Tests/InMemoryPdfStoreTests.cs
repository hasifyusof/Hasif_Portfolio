using FluentAssertions;
using Portfolio.Application.PdfToolkit;
using Portfolio.Domain.PdfToolkit;
using Portfolio.Infrastructure.PdfToolkit;

namespace Portfolio.Tests;

[TestClass]
public sealed class InMemoryPdfStoreTests
{
    [TestMethod]
    public async Task SaveAsyncAndGetAsync_ReturnStoredDocumentWithCopiedContent()
    {
        using var store = CreateStore();
        var contents = new byte[] { 1, 2, 3 };

        var saved = await store.SaveAsync("report.pdf", contents, pageCount: 2);
        contents[0] = 9;
        var retrieved = await store.GetAsync(saved.Document.Id);

        Assert.IsNotNull(retrieved);
        Assert.AreEqual("report.pdf", retrieved.Document.FileName);
        Assert.AreEqual(2, retrieved.Document.PageCount);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, retrieved.Contents.ToArray());
    }

    [TestMethod]
    public async Task SaveAsync_ThrowsWhenDocumentExceedsConfiguredFileLimit()
    {
        using var store = CreateStore(maximumFileSizeBytes: 2);

        Func<Task> act = () => store.SaveAsync("large.pdf", new byte[] { 1, 2, 3 }, pageCount: 1);

        var exception = await act.Should().ThrowAsync<PdfOperationException>();

        exception.Which.Code.Should().Be("file_too_large");
    }

    [TestMethod]
    public async Task GetAsync_ReturnsNullAfterConfiguredRetentionExpires()
    {
        var timeProvider = new ManualTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        using var store = CreateStore(timeProvider, retention: TimeSpan.FromSeconds(10));
        var saved = await store.SaveAsync("temporary.pdf", new byte[] { 1 }, pageCount: 1);
        timeProvider.Advance(TimeSpan.FromSeconds(11));

        var retrieved = await store.GetAsync(saved.Document.Id);

        Assert.IsNull(retrieved);
    }

    [TestMethod]
    public async Task SaveAsync_EnforcesAggregateMemoryLimitAndFreesCapacityOnRemoval()
    {
        using var store = CreateStore(maximumFileSizeBytes: 4, maximumInMemoryBytes: 4);
        var saved = await store.SaveAsync("first.pdf", new byte[] { 1, 2, 3 }, pageCount: 1);

        Func<Task> overLimit = () => store.SaveAsync("second.pdf", new byte[] { 4, 5 }, pageCount: 1);

        var exception = await overLimit.Should().ThrowAsync<PdfOperationException>();
        exception.Which.Code.Should().Be("memory_limit_exceeded");
        Assert.IsTrue(await store.RemoveAsync(saved.Document.Id));
        var savedAfterRemoval = await store.SaveAsync("second.pdf", new byte[] { 4, 5 }, pageCount: 1);
        Assert.AreEqual("second.pdf", savedAfterRemoval.Document.FileName);
    }

    private static InMemoryPdfStore CreateStore(
        TimeProvider? timeProvider = null,
        int maximumFileSizeBytes = 25 * 1024 * 1024,
        long maximumInMemoryBytes = 250 * 1024 * 1024,
        TimeSpan? retention = null) =>
        new(new PdfToolkitOptions
        {
            MaximumFileSizeBytes = maximumFileSizeBytes,
            MaximumInMemoryBytes = Math.Max(maximumInMemoryBytes, maximumFileSizeBytes),
            InMemoryRetention = retention ?? TimeSpan.FromMinutes(30)
        }, timeProvider);

    private sealed class ManualTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
    }
}
