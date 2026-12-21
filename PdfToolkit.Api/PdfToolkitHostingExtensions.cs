using Microsoft.AspNetCore.Http.Features;
using Portfolio.Application.DataToInsight;
using Portfolio.Application.DataToInsight.Interfaces;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Infrastructure.DataToInsight.Analytics;
using Portfolio.Infrastructure.DataToInsight.Import;
using Portfolio.Infrastructure.DataToInsight.Profiling;
using Portfolio.Infrastructure.DataToInsight.Services;
using Portfolio.Infrastructure.DataToInsight.Storage;
using Portfolio.Infrastructure.DataToInsight.Visualization;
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
        var dataInsightOptions = builder.Configuration
            .GetSection(DataInsightOptions.SectionName)
            .Get<DataInsightOptions>() ?? new DataInsightOptions();
        options.Validate();
        dataInsightOptions.Validate();
        var maximumUploadSize = Math.Max(options.MaximumFileSizeBytes, dataInsightOptions.MaximumFileSizeBytes);

        builder.WebHost.ConfigureKestrel(serverOptions =>
            serverOptions.Limits.MaxRequestBodySize = maximumUploadSize + 65_536L);
        builder.Services.Configure<FormOptions>(formOptions =>
            formOptions.MultipartBodyLengthLimit = maximumUploadSize + 65_536L);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<PdfApiExceptionHandler>();
        builder.Services.AddAntiforgery();
        builder.Services.AddSingleton(options);
        builder.Services.AddSingleton(dataInsightOptions);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IDataSetStore, InMemoryDatasetStore>();
        builder.Services.AddSingleton<IDataImportService, DataImportService>();
        builder.Services.AddSingleton<IDataProfiler, DataProfiler>();
        builder.Services.AddSingleton<IDataAnalysisService, DataAnalysisService>();
        builder.Services.AddSingleton<IDataVisualizationService, DataVisualizationService>();
        builder.Services.AddSingleton<IDataInsightService, DataInsightService>();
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

    public static WebApplication MapDataToInsightEndpoints(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapDataInsightEndpoints();
        return app;
    }
}
