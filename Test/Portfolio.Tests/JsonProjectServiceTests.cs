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

        Assert.AreEqual(2, projects.Count);
        Assert.AreEqual("personalized-job-assistant", projects[0].Id);
        Assert.AreEqual("Personalized Job Assistant", projects[0].Name);
        Assert.AreEqual("Completed", projects[0].Status);
        Assert.IsTrue(projects[0].Technologies.Contains("React"));
    }

    [TestMethod]
    public async Task GetByIdAsync_MatchesIdentifierWithoutCaseSensitivity()
    {
        var project = await _service.GetByIdAsync("PERSONALIZED-JOB-ASSISTANT");

        Assert.IsNotNull(project);
        Assert.AreEqual("personalized-job-assistant", project.Id);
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
