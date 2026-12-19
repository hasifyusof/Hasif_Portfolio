using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Application.PdfToolkit.Contracts;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Domain.PdfToolkit;

namespace PdfToolkit.Api.Endpoints;

internal static class PdfOperationJobEndpoints
{
    public static WebApplication MapPdfOperationJobEndpoints(this WebApplication app)
    {
        app.MapGet("/api/pdf/jobs/{id:guid}", GetAsync)
            .WithName("GetPdfOperationJob")
            .WithTags("PDF operations")
            .WithSummary("Get PDF operation job status")
            .Produces<PdfOperationJobResponse>()
            .Produces(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<Results<Ok<PdfOperationJobResponse>, NotFound>> GetAsync(
        Guid id,
        IPdfOperationJobStore jobs,
        CancellationToken cancellationToken)
    {
        var job = await jobs.GetAsync(id, cancellationToken);
        if (job is null)
        {
            return TypedResults.NotFound();
        }

        var response = new PdfOperationJobResponse(
            job.Id,
            job.Status.ToString().ToLowerInvariant(),
            job.Results.Select(ToResponse).ToArray(),
            job.ErrorCode,
            job.CreatedAt,
            job.UpdatedAt,
            job.ExpiresAt);
        return TypedResults.Ok(response);
    }

    private static PdfDocumentResponse ToResponse(PdfDocument document) => new(
        document.Id,
        document.FileName,
        document.SizeInBytes,
        document.PageCount,
        document.CreatedAt,
        document.ExpiresAt);
}
