using Microsoft.AspNetCore.Http.Features;
using PdfToolkit.Api.Endpoints;
using PdfToolkit.Api.Middleware;
using Portfolio.Application.PdfToolkit;
using Portfolio.Application.PdfToolkit.Interfaces;
using Portfolio.Application.PdfToolkit.Services;
using Portfolio.Infrastructure.PdfToolkit;
using PdfToolkit.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var pdfToolkitOptions = builder.Configuration
    .GetSection(PdfToolkitOptions.SectionName)
    .Get<PdfToolkitOptions>() ?? new PdfToolkitOptions();
pdfToolkitOptions.Validate();

builder.WebHost.ConfigureKestrel(serverOptions =>
    serverOptions.Limits.MaxRequestBodySize = pdfToolkitOptions.MaximumFileSizeBytes + 65_536L);
builder.Services.Configure<FormOptions>(formOptions =>
    formOptions.MultipartBodyLengthLimit = pdfToolkitOptions.MaximumFileSizeBytes + 65_536L);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<PdfApiExceptionHandler>();
builder.Services.AddAntiforgery();
builder.Services.AddSingleton(pdfToolkitOptions);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPdfDocumentStore, InMemoryPdfStore>();
builder.Services.AddSingleton<IPdfTextExtractor, PdfPigTextExtractor>();
builder.Services.AddSingleton<IPdfDocumentProcessor, PdfSharpDocumentProcessor>();
builder.Services.AddSingleton<IPdfToolkitService, PdfToolkitService>();
builder.Services.AddSingleton<IPdfOperationQueue, InMemoryPdfOperationQueue>();
builder.Services.AddSingleton<IPdfOperationJobStore, InMemoryPdfOperationJobStore>();
builder.Services.AddHostedService<PdfOperationWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAntiforgery();
app.MapGet("/health", () => TypedResults.Ok(new { status = "healthy" }));
app.MapPdfDocumentEndpoints();
app.MapPdfOperationEndpoints();
app.MapPdfOperationJobEndpoints();

app.Run();
