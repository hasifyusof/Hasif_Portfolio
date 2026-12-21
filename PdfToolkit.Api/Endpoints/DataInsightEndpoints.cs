using System.Net.Mime;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Contracts;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Domain.DataToInsight;

namespace PdfToolkit.Api.Endpoints;

internal static class DataInsightEndpoints
{
    public static WebApplication MapDataInsightEndpoints(this WebApplication app)
    {
        var datasets = app.MapGroup("/api/data-insight/datasets").WithTags("Data to Insight");

        datasets.MapPost("", UploadAsync)
            .WithName("UploadInsightDataset")
            .WithSummary("Upload and profile a CSV or Excel dataset")
            .Produces<DatasetSummary>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .DisableAntiforgery();

        datasets.MapGet("/{id:guid}", GetAsync)
            .WithName("GetInsightDataset")
            .Produces<DatasetSummary>()
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapGet("/{id:guid}/preview", PreviewAsync)
            .WithName("GetInsightDatasetPreview")
            .Produces<DatasetPreview>()
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapGet("/{id:guid}/profile", ProfileAsync)
            .WithName("GetInsightDatasetProfile")
            .Produces<DatasetProfile>()
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapPost("/{id:guid}/analysis", AnalyzeAsync)
            .WithName("AnalyzeInsightDataset")
            .Produces<IReadOnlyList<DataInsight>>()
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapGet("/{id:guid}/insights", InsightsAsync)
            .WithName("GetInsightDatasetInsights")
            .Produces<IReadOnlyList<DataInsight>>()
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapGet("/{id:guid}/visualizations/recommendations", RecommendationsAsync)
            .WithName("GetInsightVisualizationRecommendations")
            .Produces<IReadOnlyList<VisualizationConfiguration>>()
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapPost("/{id:guid}/visualizations", VisualizeAsync)
            .WithName("CreateInsightVisualization")
            .Produces<VisualizationResult>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapGet("/{id:guid}/export", ExportAsync)
            .WithName("ExportInsightDatasetSummary")
            .Produces(StatusCodes.Status200OK, contentType: "text/csv")
            .Produces(StatusCodes.Status404NotFound);

        datasets.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteInsightDataset")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> UploadAsync(
        IFormFile file,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid? workspaceId,
        DataInsightOptions options,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
        {
            return TypedResults.Problem("Choose a non-empty CSV or Excel file.", statusCode: StatusCodes.Status400BadRequest, title: "Empty dataset");
        }

        if (file.Length > options.MaximumFileSizeBytes)
        {
            return TypedResults.Problem($"The upload exceeds the {options.MaximumFileSizeBytes / (1024 * 1024)} MB limit.", statusCode: StatusCodes.Status400BadRequest, title: "Dataset too large");
        }

        await using var memory = new MemoryStream(checked((int)file.Length));
        await file.CopyToAsync(memory, cancellationToken);
        var dataset = await service.UploadAsync(file.FileName, memory.ToArray(), workspaceId, cancellationToken);
        return TypedResults.Created($"/api/data-insight/datasets/{dataset.Id}", ToSummary(dataset));
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var dataset = await service.GetAsync(workspaceId, id, cancellationToken);
        return dataset is null ? TypedResults.NotFound() : TypedResults.Ok(ToSummary(dataset));
    }

    private static async Task<IResult> PreviewAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var preview = await service.GetPreviewAsync(workspaceId, id, cancellationToken: cancellationToken);
        return preview is null ? TypedResults.NotFound() : TypedResults.Ok(preview);
    }

    private static async Task<IResult> ProfileAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var profile = await service.GetProfileAsync(workspaceId, id, cancellationToken);
        return profile is null ? TypedResults.NotFound() : TypedResults.Ok(profile);
    }

    private static async Task<IResult> AnalyzeAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var insights = await service.AnalyzeAsync(workspaceId, id, cancellationToken);
        return insights is null ? TypedResults.NotFound() : TypedResults.Ok(insights);
    }

    private static async Task<IResult> InsightsAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var insights = await service.GetInsightsAsync(workspaceId, id, cancellationToken);
        return insights is null ? TypedResults.NotFound() : TypedResults.Ok(insights);
    }

    private static async Task<IResult> RecommendationsAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var recommendations = await service.GetRecommendationsAsync(workspaceId, id, cancellationToken);
        return recommendations is null ? TypedResults.NotFound() : TypedResults.Ok(recommendations);
    }

    private static async Task<IResult> VisualizeAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        VisualizationConfiguration configuration,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var result = await service.GenerateVisualizationAsync(workspaceId, id, configuration, cancellationToken);
        return result is null ? TypedResults.NotFound() : TypedResults.Ok(result);
    }

    private static async Task<IResult> ExportAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken)
    {
        var dataset = await service.GetAsync(workspaceId, id, cancellationToken);
        if (dataset is null)
        {
            return TypedResults.NotFound();
        }

        var profile = await service.GetProfileAsync(workspaceId, id, cancellationToken);
        var insights = await service.GetInsightsAsync(workspaceId, id, cancellationToken);
        if (profile is null || insights is null)
        {
            return TypedResults.NotFound();
        }

        var csv = new System.Text.StringBuilder("Section,Name,Value\r\n");
        csv.Append("Dataset,File name,").Append(Csv(dataset.FileName)).Append("\r\n")
            .Append("Dataset,Rows,").Append(dataset.Rows.Count).Append("\r\n")
            .Append("Dataset,Columns,").Append(dataset.Columns.Count).Append("\r\n")
            .Append("Dataset,Duplicate rows,").Append(profile.DuplicateRows).Append("\r\n");
        foreach (var column in profile.Columns)
        {
            csv.Append("Column,").Append(Csv(column.Name)).Append(",").Append(Csv($"{column.DataType}; missing {column.MissingValues} ({column.MissingPercentage:0.##}%); unique {column.UniqueValues}; min {column.Minimum}; max {column.Maximum}; mean {column.Mean}; median {column.Median}; standard deviation {column.StandardDeviation}" )).Append("\r\n");
        }

        foreach (var insight in insights)
        {
            csv.Append("Insight,").Append(Csv(insight.Title)).Append(',').Append(Csv(insight.Description)).Append("\r\n");
        }

        return TypedResults.File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", "data-insight-summary.csv");
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        [FromHeader(Name = "X-Data-Insight-Workspace")] Guid workspaceId,
        IDataInsightService service,
        CancellationToken cancellationToken) =>
        await service.DeleteAsync(workspaceId, id, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static DatasetSummary ToSummary(Dataset dataset) => new(
        dataset.Id,
        dataset.WorkspaceId,
        dataset.FileName,
        dataset.CreatedAt,
        dataset.ExpiresAt,
        dataset.SizeInBytes,
        dataset.Rows.Count,
        dataset.Columns.Count,
        dataset.Columns);

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
}
