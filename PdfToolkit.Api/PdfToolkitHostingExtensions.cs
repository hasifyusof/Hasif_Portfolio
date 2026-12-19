using Microsoft.AspNetCore.Http.Features;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Infrastructure.PdfToolkit;
using PdfToolkit.Api.Endpoints;
using PdfToolkit.Api.Middleware;
using PdfToolkit.Api.Services;

namespace PdfToolkit.Api;

public static class PdfToolkitHostingExtensions
{
    public static WebApplicationBuilder AddPdfToolkitApi(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = builder.Configuration
            .GetSection(PdfToolkitOptions.SectionName)
            .Get<PdfToolkitOptions>() ?? new PdfToolkitOptions();
        options.Validate();

        builder.WebHost.ConfigureKestrel(serverOptions =>
            serverOptions.Limits.MaxRequestBodySize = options.MaximumFileSizeBytes + 65_536L);
        builder.Services.Configure<FormOptions>(formOptions =>
            formOptions.MultipartBodyLengthLimit = options.MaximumFileSizeBytes + 65_536L);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<PdfApiExceptionHandler>();
        builder.Services.AddAntiforgery();
        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IPdfDocumentStore, InMemoryPdfStore>();
        builder.Services.AddSingleton<IPdfTextExtractor, PdfPigTextExtractor>();
        builder.Services.AddSingleton<IPdfDocumentProcessor, PdfSharpDocumentProcessor>();
        builder.Services.AddSingleton<IPdfToolkitService, PdfToolkitService>();
        builder.Services.AddSingleton<IPdfOperationQueue, InMemoryPdfOperationQueue>();
        builder.Services.AddSingleton<IPdfOperationJobStore, InMemoryPdfOperationJobStore>();
        builder.Services.AddHostedService<PdfOperationWorker>();

        return builder;
    }

    public static WebApplication MapPdfToolkitEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGet("/health", () => TypedResults.Ok(new { status = "healthy" }));
        app.MapPdfDocumentEndpoints();
        app.MapPdfOperationEndpoints();
        app.MapPdfOperationJobEndpoints();

        return app;
    }
}
