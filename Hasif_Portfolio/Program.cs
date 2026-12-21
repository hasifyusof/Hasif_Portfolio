using Hasif_Portfolio.Components;
using Hasif_Portfolio.Services;
using PdfToolkit.Api;
using Portfolio.Domain.Services;
using Portfolio.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);
var pdfToolkitClientOptions = builder.Configuration
    .GetSection(PdfToolkitClientOptions.SectionName)
    .Get<PdfToolkitClientOptions>() ?? new PdfToolkitClientOptions();
if (!Uri.TryCreate(pdfToolkitClientOptions.BaseAddress, UriKind.Absolute, out var pdfToolkitApiAddress))
{
    throw new InvalidOperationException("The configured PDF Toolkit API base address must be an absolute URI.");
}

builder.AddPdfToolkitApi();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton<MarkdownHtmlRenderer>();
builder.Services.AddSingleton<IBlogService, MarkdownBlogService>();
builder.Services.AddSingleton<IProjectService, JsonProjectService>();
builder.Services.AddSingleton(pdfToolkitClientOptions);
builder.Services.AddHttpClient<IPdfToolkitApiClient, PdfToolkitApiClient>(client =>
    client.BaseAddress = pdfToolkitApiAddress);
builder.Services.AddHttpClient<IDataInsightApiClient, DataToInsightApiClient>(client =>
    client.BaseAddress = pdfToolkitApiAddress);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    app.UseExceptionHandler();
}
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/not-found"));
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapPdfToolkitEndpoints();
app.MapDataToInsightEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
