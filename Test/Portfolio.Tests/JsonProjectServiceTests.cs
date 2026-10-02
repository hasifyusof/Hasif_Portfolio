using FluentAssertions;
using Portfolio.Infrastructure.Services;

namespace Portfolio.Tests;

[TestClass]
public sealed class JsonProjectServiceTests
{
    private readonly JsonProjectService _service = new();

    [TestMethod]
    public async Task GetAllAsync_ReturnsEmbeddedProjects()
    {
        var projects = await _service.GetAllAsync();

        Assert.AreEqual(3, projects.Count);
        Assert.AreEqual("portfolio-platform", projects[0].Id);
        Assert.AreEqual("Portfolio Platform", projects[0].Name);
        Assert.IsTrue(projects[0].Technologies.Contains("Blazor Server"));
    }

    [TestMethod]
    public async Task GetByIdAsync_MatchesIdentifierWithoutCaseSensitivity()
    {
        var project = await _service.GetByIdAsync("PORTFOLIO-PLATFORM");

        Assert.IsNotNull(project);
        Assert.AreEqual("portfolio-platform", project.Id);
    }

    [TestMethod]
    public async Task GetByIdAsync_ReturnsNullForUnknownIdentifier()
    {
        var project = await _service.GetByIdAsync("missing-project");

        Assert.IsNull(project);
    }

    [TestMethod]
    public async Task GetByIdAsync_ThrowsForNullIdentifier()
    {
        Func<Task> act = () => _service.GetByIdAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [TestMethod]
    public async Task GetByIdAsync_ThrowsForWhitespaceIdentifier()
    {
        Func<Task> act = () => _service.GetByIdAsync(" ");

        await act.Should().ThrowAsync<ArgumentException>();
    }
}
