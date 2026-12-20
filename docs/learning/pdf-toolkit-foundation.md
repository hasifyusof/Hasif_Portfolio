# PDF Toolkit Foundation

## Architecture

The `Hasif_Portfolio` Blazor Server app hosts both the website and PDF API on HTTPS port 7255. `PdfToolkit.Api` provides reusable endpoint and service-registration extensions; its separate host remains available for standalone operation but is not needed when running the portfolio app.

```text
Browser
  -> Hasif_Portfolio on https://localhost:7255
	   ├── Blazor page: Components/Pages/PdfToolkit.razor
	   └── PDF endpoints: /api/pdf/*
			├── Portfolio.Application/PdfToolkit
			│    Commands, service contracts, processor/store interfaces, options
			├── Portfolio.Domain/PdfToolkit
			│    PDF document/page models and operation exceptions
			└── Portfolio.Infrastructure/PdfToolkit
				 In-memory document store and PDF processors
```

The `Portfolio.Domain` project has no project dependencies. `Portfolio.Application` references Domain, and `Portfolio.Infrastructure` implements Application contracts. The Blazor host registers the PDF backend services and maps its routes alongside the existing portfolio pages. The typed server-side HTTP client calls the same host at `https://localhost:7255/`; it does not require a separate listener on port 5050.

## Navigation and page flow

```text
Projects page navigation link
	   -> App.razor enables InteractiveServer for Routes and HeadOutlet
	   -> Blazor Router in Components/Routes.razor
	   -> route /pdf-toolkit resolves to PdfToolkit.razor
	   -> MainLayout renders the page in @Body
```

The PDF Toolkit link is available from the Projects page navigation and routes to the dedicated page; it does not create another frontend application. The app-level Interactive Server render mode is required for file-input events, preview controls, and PDF operations to run. The Blazor page uploads PDFs, previews them with PDF.js, supports merge/split/compress/organize operations, and lets users download or delete outputs. The editor supports reordering, rotating, and removing pages; extraction is available through split page groups.

## PDF Toolkit workspace layout

The page keeps a full-width introduction and upload area above its document workspace. On desktop, the workspace maps the Figma editor structure to three existing functional regions: the document list on the left, the PDF.js preview in the main canvas, and processing/page controls in a right-hand rail. Processed outputs remain grouped beneath the workspace. At tablet widths the document list spans the top, with preview and tools side by side; on mobile all regions stack vertically.

This is a layout-only translation in `Components/Pages/PdfToolkit.razor` and its isolated stylesheet. Existing interaction handlers, API calls, validation, and processing behavior remain in the page; the stylesheet continues to use the portfolio's existing color variables, type, and control styles rather than Figma's visual styling.

## In-memory retention

`PdfToolkitOptions` configures the maximum upload size, aggregate in-memory storage capacity, maximum files per operation, in-memory retention, and background-processing threshold. The initial limits are 25 MB per file and 250 MB of retained PDF bytes. `InMemoryPdfStore` copies document bytes on write and read, enforces both storage limits, assigns an expiry time, and uses a disposable timer to remove expired documents. The operation-job store also removes expired job metadata. The API reads these values from its `PdfToolkit` configuration section.

## Processing flow

The Blazor Server component calls the PDF endpoints through a typed `HttpClient` targeting the same host and port. The host validates uploads, processes small operations inline, and queues operations above the configured size threshold for its hosted worker. `PdfSharpDocumentProcessor` implements merge, split, compression, and page organization; `PdfPigTextExtractor` extracts text. Files and jobs remain in process memory until removal or configured expiration. API errors use Problem Details responses.

The host exposes `/health`, document upload/content/text/delete endpoints, merge/split/compress/organize endpoints, and job status endpoints under `/api/pdf`. PDF.js renders previews in the existing browser UI; it is not a second frontend application. The Blazor build copies PDF.js modules from `node_modules` into `wwwroot/lib/pdfjs` before static-asset discovery so the development and published asset manifests resolve the same files.

## Verified library versions and licenses

Versions checked against NuGet and upstream release metadata on 2026-12-13:

| Library | Recommended version | License | Compatibility and notes |
| --- | --- | --- | --- |
| PDFsharp | 6.2.4 | MIT | NuGet package supports `net10.0`; prefer this stable release over 7.0.0-preview-2, which is AGPL-3.0-only and dual licensing terms apply. |
| PdfPig | 0.1.16 | Apache-2.0 | Stable NuGet release; NuGet reports .NET 10 compatibility via its supported target frameworks. Before 1.0, minor releases may change public APIs. |
| PDF.js (`pdfjs-dist`) | 6.5.438 | Apache-2.0 | Current upstream stable release for browser-side previews. |

References: [PDFsharp 6.2.4](https://www.nuget.org/packages/PDFsharp/6.2.4), [PDFsharp license](https://github.com/empira/PDFsharp/blob/master/LICENSE), [PdfPig package](https://www.nuget.org/packages/PdfPig/0.1.16), [PdfPig license](https://github.com/UglyToad/PdfPig/blob/master/LICENSE), [PDF.js release](https://github.com/mozilla/pdf.js/releases/tag/v6.5.438), [PDF.js license](https://github.com/mozilla/pdf.js/blob/master/LICENSE).

## Verification

From the repository root:

```powershell
dotnet build Hasif_Portfolio.slnx
dotnet test Test/Portfolio.Tests/Portfolio.Tests.csproj
dotnet run --project Hasif_Portfolio/Hasif_Portfolio.csproj
```

The portfolio launch profile binds only to `https://localhost:7255`. In Visual Studio, set `Hasif_Portfolio` as the startup project and do not launch `PdfToolkit.Api` separately. The PDF API endpoints are hosted by the portfolio app.
