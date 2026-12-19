using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.PdfToolkit.Contracts;
using Portfolio.Domain.PdfToolkit;

namespace Hasif_Portfolio.Services;

public interface IPdfToolkitApiClient
{
    Task<PdfDocumentResponse> UploadAsync(IBrowserFile file, CancellationToken cancellationToken = default);

    Task<byte[]> GetContentAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PdfOperationSubmissionResponse> MergeAsync(MergePdfRequest request, CancellationToken cancellationToken = default);

    Task<PdfOperationSubmissionResponse> SplitAsync(SplitPdfRequest request, CancellationToken cancellationToken = default);

    Task<PdfOperationSubmissionResponse> CompressAsync(CompressPdfRequest request, CancellationToken cancellationToken = default);

    Task<PdfOperationSubmissionResponse> OrganizeAsync(OrganizePdfRequest request, CancellationToken cancellationToken = default);

    Task<PdfOperationJobResponse> GetJobAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class PdfToolkitApiClient(HttpClient httpClient, PdfToolkitClientOptions options) : IPdfToolkitApiClient
{
    public async Task<PdfDocumentResponse> UploadAsync(IBrowserFile file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.Size <= 0 || file.Size > options.MaximumFileSizeBytes)
        {
            throw new PdfToolkitApiException(
                HttpStatusCode.BadRequest,
                $"Choose a non-empty PDF no larger than {options.MaximumFileSizeBytes / (1024 * 1024)} MB.");
        }

        await using var fileStream = file.OpenReadStream(options.MaximumFileSizeBytes, cancellationToken);
        using var form = new MultipartFormDataContent();
        using var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "file", Path.GetFileName(file.Name));

        using var response = await httpClient.PostAsync("api/pdf/documents", form, cancellationToken);
        return await ReadResponseAsync<PdfDocumentResponse>(response, cancellationToken);
    }

    public async Task<byte[]> GetContentAsync(Guid id, CancellationToken cancellationToken = default) =>
        await GetBytesAsync($"api/pdf/documents/{id}/content", cancellationToken);

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync($"api/pdf/documents/{id}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public Task<PdfOperationSubmissionResponse> MergeAsync(MergePdfRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/pdf/operations/merge", request, cancellationToken);

    public Task<PdfOperationSubmissionResponse> SplitAsync(SplitPdfRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/pdf/operations/split", request, cancellationToken);

    public Task<PdfOperationSubmissionResponse> CompressAsync(CompressPdfRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/pdf/operations/compress", request, cancellationToken);

    public Task<PdfOperationSubmissionResponse> OrganizeAsync(OrganizePdfRequest request, CancellationToken cancellationToken = default) =>
        PostAsync("api/pdf/operations/organize", request, cancellationToken);

    public async Task<PdfOperationJobResponse> GetJobAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"api/pdf/jobs/{id}", cancellationToken);
        return await ReadResponseAsync<PdfOperationJobResponse>(response, cancellationToken);
    }

    private async Task<PdfOperationSubmissionResponse> PostAsync<TRequest>(
        string route,
        TRequest request,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(route, request, cancellationToken);
        return await ReadResponseAsync<PdfOperationSubmissionResponse>(response, cancellationToken);
    }

    private async Task<byte[]> GetBytesAsync(string route, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(route, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private static async Task<TResponse> ReadResponseAsync<TResponse>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The PDF Toolkit API returned an empty response body.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(cancellationToken: cancellationToken);
        throw new PdfToolkitApiException(
            response.StatusCode,
            problem?.Detail ?? problem?.Title ?? "The PDF Toolkit request failed.");
    }
}

public sealed class PdfToolkitApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
