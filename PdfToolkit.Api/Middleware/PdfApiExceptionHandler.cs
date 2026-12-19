using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Domain.PdfToolkit;

namespace PdfToolkit.Api.Middleware;

internal sealed class PdfApiExceptionHandler(ILogger<PdfApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            PdfOperationException pdfException when pdfException.Code == "document_not_found" =>
                (StatusCodes.Status404NotFound, "PDF document not found", "The requested document is missing or expired."),
            PdfOperationException pdfException =>
                (StatusCodes.Status400BadRequest, "PDF operation could not be completed", pdfException.Message),
            ArgumentException argumentException =>
                (StatusCodes.Status400BadRequest, "Invalid PDF operation request", argumentException.Message),
            _ => (0, string.Empty, string.Empty)
        };

        if (statusCode == 0)
        {
            logger.LogError(exception, "Unhandled PDF Toolkit API error at {Path}.", httpContext.Request.Path);
            return false;
        }

        logger.LogInformation(exception, "Rejected PDF Toolkit request with code {ErrorCode}.",
            exception is PdfOperationException pdfError ? pdfError.Code : "unknown");
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;
    }
}
