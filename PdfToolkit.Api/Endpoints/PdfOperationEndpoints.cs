using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Contracts;
using Portfolio.Application.PdfToolkit.Commands;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Domain.PdfToolkit;

namespace PdfToolkit.Api.Endpoints;

internal static class PdfOperationEndpoints
{
    public static WebApplication MapPdfOperationEndpoints(this WebApplication app)
    {
        var operations = app.MapGroup("/api/pdf/operations").WithTags("PDF operations");

        operations.MapPost("/merge", MergeAsync)
            .WithName("MergePdfDocuments")
            .WithSummary("Merge PDF documents")
            .WithDescription("Merges uploaded PDFs immediately when small or queues larger operations.")
            .Produces<PdfOperationSubmissionResponse>()
            .Produces<PdfOperationSubmissionResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        operations.MapPost("/split", SplitAsync)
            .WithName("SplitPdfDocument")
            .WithSummary("Split a PDF into page groups")
            .Produces<PdfOperationSubmissionResponse>()
            .Produces<PdfOperationSubmissionResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        operations.MapPost("/compress", CompressAsync)
            .WithName("CompressPdfDocument")
            .WithSummary("Compress a PDF document")
            .Produces<PdfOperationSubmissionResponse>()
            .Produces<PdfOperationSubmissionResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        operations.MapPost("/organize", OrganizeAsync)
            .WithName("OrganizePdfPages")
            .WithSummary("Reorder, rotate, remove, or extract PDF pages")
            .Produces<PdfOperationSubmissionResponse>()
            .Produces<PdfOperationSubmissionResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static Task<IResult> MergeAsync(
        MergePdfRequest request,
        IPdfToolkitService toolkit,
        IPdfOperationQueue queue,
        IPdfOperationJobStore jobs,
        PdfToolkitOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.SourceDocumentIds);
        var command = request.ToCommand();
        return SubmitAsync(
            command.SourceDocumentIds,
            id => new MergePdfWorkItem(id, command),
            async ct => new[] { await toolkit.MergeAsync(command, ct) },
            toolkit,
            queue,
            jobs,
            options,
            cancellationToken);
    }

    private static Task<IResult> SplitAsync(
        SplitPdfRequest request,
        IPdfToolkitService toolkit,
        IPdfOperationQueue queue,
        IPdfOperationJobStore jobs,
        PdfToolkitOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.PageGroups);
        var command = request.ToCommand();
        return SubmitAsync(
            new[] { command.SourceDocumentId },
            id => new SplitPdfWorkItem(id, command),
            async ct => await toolkit.SplitAsync(command, ct),
            toolkit,
            queue,
            jobs,
            options,
            cancellationToken);
    }

    private static Task<IResult> CompressAsync(
        CompressPdfRequest request,
        IPdfToolkitService toolkit,
        IPdfOperationQueue queue,
        IPdfOperationJobStore jobs,
        PdfToolkitOptions options,
        CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        return SubmitAsync(
            new[] { command.SourceDocumentId },
            id => new CompressPdfWorkItem(id, command),
            async ct => new[] { await toolkit.CompressAsync(command, ct) },
            toolkit,
            queue,
            jobs,
            options,
            cancellationToken);
    }

    private static Task<IResult> OrganizeAsync(
        OrganizePdfRequest request,
        IPdfToolkitService toolkit,
        IPdfOperationQueue queue,
        IPdfOperationJobStore jobs,
        PdfToolkitOptions options,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request.Pages);
        var command = request.ToCommand();
        return SubmitAsync(
            new[] { command.SourceDocumentId },
            id => new OrganizePdfWorkItem(id, command),
            async ct => new[] { await toolkit.OrganizeAsync(command, ct) },
            toolkit,
            queue,
            jobs,
            options,
            cancellationToken);
    }

    private static async Task<IResult> SubmitAsync(
        IReadOnlyList<Guid> sourceDocumentIds,
        Func<Guid, PdfOperationWorkItem> createWorkItem,
        Func<CancellationToken, Task<IReadOnlyList<PdfDocument>>> execute,
        IPdfToolkitService toolkit,
        IPdfOperationQueue queue,
        IPdfOperationJobStore jobs,
        PdfToolkitOptions options,
        CancellationToken cancellationToken)
    {
        var totalSize = await toolkit.GetTotalInputSizeAsync(sourceDocumentIds, cancellationToken);
        if (totalSize <= options.BackgroundProcessingThresholdBytes)
        {
            var results = await execute(cancellationToken);
            return TypedResults.Ok(new PdfOperationSubmissionResponse(
                null,
                "completed",
                results.Select(ToResponse).ToArray()));
        }

        var jobId = Guid.NewGuid();
        await jobs.CreateAsync(jobId, cancellationToken);
        if (!queue.TryEnqueue(createWorkItem(jobId)))
        {
            await jobs.UpdateAsync(
                jobId,
                PdfOperationJobStatus.Failed,
                errorCode: "queue_full",
                cancellationToken: cancellationToken);
            return TypedResults.Problem(
                "The PDF operation queue is full. Please retry later.",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "PDF processing is busy");
        }

        var response = new PdfOperationSubmissionResponse(jobId, "queued", Array.Empty<PdfDocumentResponse>());
        return TypedResults.Accepted($"/api/pdf/jobs/{jobId}", response);
    }

    private static PdfDocumentResponse ToResponse(PdfDocument document) => new(
        document.Id,
        document.FileName,
        document.SizeInBytes,
        document.PageCount,
        document.CreatedAt,
        document.ExpiresAt);
}
