using FluentAssertions;
using Portfolio.Application.DataToInsight;
using Portfolio.Domain.DataToInsight;
using Portfolio.Infrastructure.DataToInsight.Storage;

namespace Portfolio.Tests;

[TestClass]
public sealed class InMemoryDatasetStoreTests
{
    [TestMethod]
    public async Task SaveAndGet_OnlyReturnsDatasetForMatchingWorkspace()
    {
        using var store = CreateStore();
        var dataset = CreateDataset(Guid.NewGuid());

        var saved = await store.SaveAsync(dataset);
        var found = await store.GetAsync(dataset.WorkspaceId, dataset.Id);
        var isolated = await store.GetAsync(Guid.NewGuid(), dataset.Id);

        found.Should().NotBeNull();
        found!.Id.Should().Be(dataset.Id);
        isolated.Should().BeNull();
        saved.Rows[0][0].Should().Be("value");
    }

    [TestMethod]
    public async Task Delete_FreesCapacityAndRejectsOtherWorkspace()
    {
        using var store = CreateStore(maximumMemoryBytes: 430);
        var workspaceId = Guid.NewGuid();
        var first = CreateDataset(workspaceId);
        await store.SaveAsync(first);

        var denied = await store.DeleteAsync(Guid.NewGuid(), first.Id);
        var removed = await store.DeleteAsync(workspaceId, first.Id);
        var replacement = await store.SaveAsync(CreateDataset(workspaceId));

        denied.Should().BeFalse();
        removed.Should().BeTrue();
        replacement.Should().NotBeNull();
    }

    [TestMethod]
    public async Task Get_RemovesExpiredDataset()
    {
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        using var store = CreateStore(clock, retention: TimeSpan.FromSeconds(10));
        var dataset = CreateDataset(Guid.NewGuid()) with { ExpiresAt = clock.GetUtcNow().AddSeconds(10) };
        await store.SaveAsync(dataset);
        clock.Advance(TimeSpan.FromSeconds(11));

        var expired = await store.GetAsync(dataset.WorkspaceId, dataset.Id);

        expired.Should().BeNull();
    }

    private static InMemoryDatasetStore CreateStore(
        TimeProvider? timeProvider = null,
        long maximumMemoryBytes = 10_000,
        TimeSpan? retention = null) =>
        new(new DataInsightOptions
        {
            MaximumFileSizeBytes = 100,
            MaximumInMemoryBytes = maximumMemoryBytes,
            InMemoryRetention = retention ?? TimeSpan.FromMinutes(30)
        }, timeProvider ?? TimeProvider.System);

    private static Dataset CreateDataset(Guid workspaceId) =>
        new(Guid.NewGuid(), workspaceId, "temporary.csv", DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddMinutes(30), 50, [new DatasetColumn(0, "Value")],
            new IReadOnlyList<string?>[] { new string?[] { "value" } });

    private sealed class ManualTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
    }
}
