using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Contracts;
using Portfolio.Domain.DataToInsight;

namespace Hasif_Portfolio.Services;

public interface IDataInsightApiClient
{
    Task<DatasetSummary> UploadAsync(IBrowserFile file, CancellationToken cancellationToken = default);

    Task<DatasetPreview> GetPreviewAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<DatasetProfile> GetProfileAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DataInsight>> AnalyzeAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VisualizationConfiguration>> GetRecommendationsAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<VisualizationResult> GenerateVisualizationAsync(Guid workspaceId, Guid datasetId, VisualizationConfiguration configuration, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);

    Task<byte[]> ExportAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default);
}

public sealed class DataToInsightApiClient(HttpClient httpClient, DataInsightOptions options) : IDataInsightApiClient
{
    private const string BaseRoute = "api/data-insight/datasets";
    private const string WorkspaceHeader = "X-Data-Insight-Workspace";

    public async Task<DatasetSummary> UploadAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Size <= 0 || file.Size > options.MaximumFileSizeBytes)
        {
            throw new DataInsightApiException(HttpStatusCode.BadRequest,
                $"Choose a non-empty CSV or Excel file no larger than {options.MaximumFileSizeBytes / (1024 * 1024)} MB.");
        }

        await using var stream = file.OpenReadStream(options.MaximumFileSizeBytes, cancellationToken);
        using var form = new MultipartFormDataContent();
        using var content = new StreamContent(stream);
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            Path.GetExtension(file.Name).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? "text/csv" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        form.Add(content, "file", Path.GetFileName(file.Name));
        using var request = new HttpRequestMessage(HttpMethod.Post, BaseRoute) { Content = form };
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        return await ReadResponseAsync<DatasetSummary>(response, cancellationToken);
    }

    public Task<DatasetPreview> GetPreviewAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        GetAsync<DatasetPreview>($"{BaseRoute}/{datasetId}/preview", workspaceId, cancellationToken);

    public Task<DatasetProfile> GetProfileAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        GetAsync<DatasetProfile>($"{BaseRoute}/{datasetId}/profile", workspaceId, cancellationToken);

    public Task<IReadOnlyList<DataInsight>> AnalyzeAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        PostAsync<IReadOnlyList<DataInsight>, object?>($"{BaseRoute}/{datasetId}/analysis", workspaceId, null, cancellationToken);

    public Task<IReadOnlyList<VisualizationConfiguration>> GetRecommendationsAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<VisualizationConfiguration>>($"{BaseRoute}/{datasetId}/visualizations/recommendations", workspaceId, cancellationToken);

    public Task<VisualizationResult> GenerateVisualizationAsync(
        Guid workspaceId,
        Guid datasetId,
        VisualizationConfiguration configuration,
        CancellationToken cancellationToken = default) =>
        PostAsync<VisualizationResult, VisualizationConfiguration>($"{BaseRoute}/{datasetId}/visualizations", workspaceId, configuration, cancellationToken);

    public async Task DeleteAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Delete, $"{BaseRoute}/{datasetId}", workspaceId);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<byte[]> ExportAsync(Guid workspaceId, Guid datasetId, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, $"{BaseRoute}/{datasetId}/export", workspaceId);
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private async Task<TResponse> GetAsync<TResponse>(string route, Guid workspaceId, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Get, route, workspaceId);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<TResponse> PostAsync<TResponse, TRequest>(
        string route,
        Guid workspaceId,
        TRequest requestBody,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Post, route, workspaceId);
        if (requestBody is not null)
        {
            request.Content = JsonContent.Create(requestBody);
        }

        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string route, Guid workspaceId)
    {
        var request = new HttpRequestMessage(method, route);
        request.Headers.Add(WorkspaceHeader, workspaceId.ToString("D"));
        return request;
    }

    private static async Task<TResponse> ReadResponseAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The Data to Insight API returned an empty response body.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: cancellationToken);
        throw new DataInsightApiException(response.StatusCode,
            problem?.Detail ?? problem?.Title ?? "The Data to Insight request could not be completed.");
    }
}

public sealed class DataInsightApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
