using System.Net.Mime;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Contracts;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Domain.PdfToolkit;

namespace PdfToolkit.Api.Endpoints;

internal static class PdfDocumentEndpoints
{
    public static WebApplication MapPdfDocumentEndpoints(this WebApplication app)
    {
        var documents = app.MapGroup("/api/pdf/documents").WithTags("PDF documents");

        documents.MapPost("", UploadAsync)
            .WithName("UploadPdfDocument")
            .WithSummary("Upload a PDF document")
            .WithDescription("Stores a validated PDF document in memory until its configured expiry time.")
            .Produces<PdfDocumentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .DisableAntiforgery();

        documents.MapGet("/{id:guid}", GetAsync)
            .WithName("GetPdfDocument")
            .WithSummary("Get PDF document metadata")
            .Produces<PdfDocumentResponse>()
            .Produces(StatusCodes.Status404NotFound);

        documents.MapGet("/{id:guid}/content", GetContentAsync)
            .WithName("GetPdfDocumentContent")
            .WithSummary("Preview or download a PDF document")
            .Produces(StatusCodes.Status200OK, contentType: MediaTypeNames.Application.Pdf)
            .Produces(StatusCodes.Status404NotFound);

        documents.MapGet("/{id:guid}/text", ExtractTextAsync)
            .WithName("ExtractPdfText")
            .WithSummary("Extract text from a PDF document")
            .Produces<PdfTextResponse>()
            .Produces(StatusCodes.Status404NotFound);

        documents.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeletePdfDocument")
            .WithSummary("Delete a PDF document")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Results<Created<PdfDocumentResponse>, BadRequest<ProblemDetails>>> UploadAsync(
        IFormFile file,
        PdfToolkitOptions options,
        IPdfToolkitService toolkit,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            return TypedResults.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The uploaded file is empty."
            });
        }

        if (file.Length > options.MaximumFileSizeBytes)
        {
            return TypedResults.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The PDF exceeds the configured file size limit."
            });
        }

        await using var memory = new MemoryStream(checked((int)file.Length));
        await file.CopyToAsync(memory, cancellationToken);
        var document = await toolkit.UploadAsync(file.FileName, memory.ToArray(), cancellationToken);
        var response = ToResponse(document);
        return TypedResults.Created($"/api/pdf/documents/{document.Id}", response);
    }

    private static async Task<Results<Ok<PdfDocumentResponse>, NotFound>> GetAsync(
        Guid id,
        IPdfToolkitService toolkit,
        CancellationToken cancellationToken)
    {
        var document = await toolkit.GetAsync(id, cancellationToken);
        return document is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(ToResponse(document.Document));
    }

    private static async Task<Results<FileContentHttpResult, NotFound>> GetContentAsync(
        Guid id,
        IPdfToolkitService toolkit,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var document = await toolkit.GetAsync(id, cancellationToken);
        if (document is null)
        {
            return TypedResults.NotFound();
        }

        var safeFileName = document.Document.FileName.Replace("\"", string.Empty, StringComparison.Ordinal);
        context.Response.Headers.ContentDisposition = $"inline; filename=\"{safeFileName}\"";
        return TypedResults.Bytes(document.Contents.ToArray(), MediaTypeNames.Application.Pdf);
    }

    private static async Task<Ok<PdfTextResponse>> ExtractTextAsync(
        Guid id,
        IPdfToolkitService toolkit,
        CancellationToken cancellationToken)
    {
        var text = await toolkit.ExtractTextAsync(id, cancellationToken);
        return TypedResults.Ok(new PdfTextResponse(id, text));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteAsync(
        Guid id,
        IPdfToolkitService toolkit,
        CancellationToken cancellationToken) =>
        await toolkit.RemoveAsync(id, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static PdfDocumentResponse ToResponse(PdfDocument document) => new(
        document.Id,
        document.FileName,
        document.SizeInBytes,
        document.PageCount,
        document.CreatedAt,
        document.ExpiresAt);
}
