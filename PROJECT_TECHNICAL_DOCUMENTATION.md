# Project Technical Documentation

## 1. Project Overview

### Executive summary & architectural role

Hasif_Portfolio is a .NET 10 Blazor Web App that presents a software-engineering portfolio, project showcase, and Markdown-backed blog. It also provides a PDF Toolkit UI for uploading PDFs, previewing them, merging, splitting, reorganizing, compressing, downloading, and deleting them. PDF documents and jobs are temporary in-memory data; the repository does not implement persistent database storage.

The main UI is interactive Blazor Server: components execute on the server and exchange UI events and rendering updates over the Blazor circuit. The PDF UI calls HTTP endpoints exposed by the PDF Toolkit API. The portfolio pages load project and blog content through domain interfaces backed by embedded JSON and Markdown resources.

### Main features

- Home page with profile, experience, skills, education, and contact information (`Components/Pages/Home.razor`).
- Project showcase loaded from embedded JSON (`Components/Pages/Projects.razor`, `ProjectCard.razor`).
- Blog index and article pages backed by embedded Markdown and metadata, rendered through a Markdown pipeline and sanitized HTML (`Blog.razor`, `BlogArticle.razor`).
- PDF upload, first-page/page navigation preview, merge, split, compression, page organization, download, and deletion (`Components/Pages/PdfToolkit.razor`).
- PDF operation API with immediate processing for smaller inputs and a bounded background queue for larger inputs.

## 2. Technology Stack

| Area | Technology | Evidence / role |
|---|---|---|
| Runtime and language | .NET 10 (`net10.0`), C# | All project files target `net10.0`; nullable reference types and implicit usings are enabled. |
| Web UI | ASP.NET Core Blazor Web App, Interactive Server | `Hasif_Portfolio/Program.cs`; `Components/App.razor` applies `InteractiveServer` to the routes and head outlet. |
| HTTP API | ASP.NET Core Minimal APIs | Endpoint groups in `PdfToolkit.Api/Endpoints/`; no MVC controller implementation was identified. |
| PDF preview | PDF.js (`pdfjs-dist` 6.5.438) | Browser ES module in `wwwroot/js/pdfToolkitPreview.js`; copied to `wwwroot/lib/pdfjs` by the UI project build target. |
| PDF processing | PDFsharp 6.2.4; PdfPig 0.1.16 | PDF document manipulation and page counting; text extraction. |
| Blog rendering and sanitization | Markdig 1.4.0; HtmlSanitizer 9.2.1039 | Markdown conversion and sanitization in `MarkdownHtmlRenderer`. |
| Tests | MSTest 4.4.1, Microsoft.NET.Test.Sdk 18.10.1, FluentAssertions 8.11.0, NSubstitute 6.2.0 | `Test/Portfolio.Tests/Portfolio.Tests.csproj`. |
| UI styles/assets | CSS, CSS isolation, Bootstrap static CSS | Component `.razor.css` files and `wwwroot`; `App.razor` references Bootstrap CSS. Bootstrap package/version is not identified in the project manifests. |

## 3. Solution & Project Structure

Solution file: `Hasif_Portfolio.slnx`.

| Project / folder | Responsibility | Important dependencies / direction |
|---|---|---|
| `Portfolio.Domain` | Portfolio models and service contracts (`Project`, `BlogPost`, `IBlogService`, `IProjectService`); PDF document/page models and domain exception. | No project or package references. |
| `Portfolio.Application` | PDF use-case contracts: commands, request/response records, processing/storage/job/queue abstractions, job state, and `IPdfToolkitService`. | References `Portfolio.Domain`. |
| `Portfolio.Infrastructure` | Implements portfolio content services and PDF processing, storage, and queue; embeds project/blog content. | References Domain and Application; uses Markdig, HtmlSanitizer, PDFsharp, and PdfPig. |
| `PdfToolkit.Api` | Minimal API endpoints, PDF service registration, exception handler, and hosted background worker. Can run as its own executable. | References Application and Infrastructure; uses the shared ASP.NET Core framework. |
| `Hasif_Portfolio` | Blazor UI, routing/layout, portfolio pages, PDF API HTTP client, and hosting composition. It also references/maps PDF Toolkit endpoints in-process. | References Domain, Infrastructure, and `PdfToolkit.Api`; uses ASP.NET Core Web SDK and `pdfjs-dist`. |
| `Test/Portfolio.Tests` | Unit tests for project/blog services, PDF storage, and PDFsharp processing. | References Domain, Application, Infrastructure; uses MSTest, FluentAssertions, and NSubstitute. |
| `docs/learning/` | Existing topic guides for prior portfolio and PDF Toolkit work. | Documentation only. |

### Key source-file inventory

| File | Purpose and dependency direction |
|---|---|
| `Hasif_Portfolio/Program.cs` | UI host composition: registers Blazor, portfolio services, PDF HTTP client, API services/endpoints, and middleware. |
| `Hasif_Portfolio/Components/App.razor`, `Components/Routes.razor`, `Components/Layout/MainLayout.razor`, `Components/Layout/NavMenu.razor` | HTML document, router, shared shell, and navigation; routes render page components within the layout. |
| `Hasif_Portfolio/Components/Pages/Home.razor`, `Projects.razor`, `ProjectCard.razor`, `Blog.razor`, `BlogArticle.razor` | Portfolio presentation; Projects and Blog pages call domain contracts via DI. |
| `Hasif_Portfolio/Components/Pages/PdfToolkit.razor` | PDF workspace UI; invokes `IPdfToolkitApiClient`, JS interop, and component-local state handlers. |
| `Hasif_Portfolio/Services/PdfToolkitApiClient.cs`, `PdfToolkitClientOptions.cs` | Typed HTTP boundary from the Blazor component to PDF API routes; config shape in `PdfToolkitApi`. |
| `Portfolio.Domain/Services/IProjectService.cs`, `IBlogService.cs`, `Portfolio.Domain/Models/` | Portfolio service contracts and returned models; consumed by UI and implemented by Infrastructure. |
| `Portfolio.Application/PdfToolkit/Contracts/`, `Commands/`, `Interfaces/`, `Services/IPdfToolkitService.cs` | PDF request/response types, operation commands, and abstractions consumed by API/Infrastructure. |
| `Portfolio.Infrastructure/Services/JsonProjectService.cs`, `MarkdownBlogService.cs`, `MarkdownHtmlRenderer.cs` | Embedded content access, Markdown rendering, and HTML sanitization; implementations of Domain contracts. |
| `Portfolio.Infrastructure/PdfToolkit/PdfToolkitService.cs`, `PdfSharpDocumentProcessor.cs`, `PdfPigTextExtractor.cs` | PDF use-case orchestration and PDFsharp/PdfPig processing. |
| `Portfolio.Infrastructure/PdfToolkit/InMemoryPdfStore.cs`, `InMemoryPdfOperationQueue.cs`, `InMemoryPdfOperationJobStore.cs` | Transient document storage, bounded work queue, and expiring operation-job records. |
| `PdfToolkit.Api/PdfToolkitHostingExtensions.cs`, `Endpoints/*.cs`, `Middleware/PdfApiExceptionHandler.cs`, `Services/PdfOperationWorker.cs` | API DI/endpoint composition, HTTP handlers, exception mapping, and background processing. |
| `Test/Portfolio.Tests/*Tests.cs` | Tests for content services, sanitization, PDF storage, and PDFsharp transformations. |

The project called `Portfolio.Domain` serves the domain role; there is no project named `Portfolio.Core`. There is no separate database/repository project or EF Core package reference identified. `Portfolio.Infrastructure` embeds `Data/projects.json`, `Data/blog-posts.json`, and `Data/Blog/*.md` as assembly resources.

## 4. System Architecture

The portfolio content path uses interfaces to keep Blazor pages independent of the embedded-resource implementation. At startup, `Hasif_Portfolio/Program.cs` registers `IBlogService` as `MarkdownBlogService` and `IProjectService` as `JsonProjectService`. Both are singletons; the Markdown renderer is also a singleton. The page components inject those interfaces and receive typed domain models.

The PDF feature follows a layered path: Blazor component → typed HTTP client → Minimal API → application service contract → infrastructure service → processor/store abstractions and implementations. The API is assembled by `PdfToolkitHostingExtensions.AddPdfToolkitApi()` and `.MapPdfToolkitEndpoints()`. These are called by both the UI host and the standalone API host. The UI project therefore exposes PDF endpoints itself, while `PdfToolkit.Api` can also be started independently. The UI's `PdfToolkitApi:BaseAddress` determines which host it calls; the checked-in default is `https://localhost:7255/`, matching the UI launch profile.

PDF storage, the operation queue, and operation job records are in-memory singleton services. They are not shared across separate processes: if the UI client is configured to call a standalone API process, upload/operation requests all need to go to that same API process. No external storage, database, authentication provider, or durable queue was identified.

## 5. Backend-to-Frontend Flow

### Portfolio content flow

1. `Projects.razor` calls `IProjectService.GetAllAsync()` during `OnInitializedAsync`; the implementation reads the embedded `projects.json` resource and deserializes `Project` records.
2. The page renders each project with `ProjectCard.razor`.
3. `Blog.razor` similarly calls `IBlogService.GetAllAsync()`. `MarkdownBlogService` reads embedded metadata, sorts by publication date descending, and returns summaries.
4. A link navigates to `/blog/{Slug}`. `BlogArticle.razor` passes the route parameter to `GetBySlugAsync`; the service validates the slug, loads the corresponding embedded Markdown resource, and returns sanitized rendered HTML.
5. The Blazor renderer updates the interactive page. These content calls are in-process service calls, not HTTP API requests.

### PDF Toolkit flow

1. The user selects PDF files or an operation in `Components/Pages/PdfToolkit.razor`. The component validates some input client-side and updates busy/status/error state.
2. `IPdfToolkitApiClient` (`PdfToolkitApiClient`) streams the selected `IBrowserFile` into multipart form data or sends JSON operation requests via `HttpClient`. The base address comes from `PdfToolkitApi` configuration.
3. Minimal API handlers in `PdfToolkit.Api/Endpoints/` validate request-specific constraints and call `IPdfToolkitService`. Upload has explicit empty-file and configured size checks. The application service checks the `%PDF-` signature, parses page count, enforces configured limits, and uses `IPdfDocumentStore` to save a copy.
4. `PdfToolkitService` retrieves source bytes and delegates page operations to `IPdfDocumentProcessor`. `PdfSharpDocumentProcessor` uses PDFsharp for merge/split/compress/organize and page count; `PdfPigTextExtractor` extracts text when requested.
5. Operations with total source size at or below `BackgroundProcessingThresholdBytes` (default 10 MiB) run in the API request and return `200 OK` with output metadata. Larger requests create an in-memory job and enqueue a work item. The API returns `202 Accepted` with a job URL; `PdfOperationWorker` processes the item and updates the job store.
6. For queued jobs, the UI polls `GET /api/pdf/jobs/{id}` once per second until status is `completed` or `failed`. It adds completed output documents to the workspace.
7. On selection, the UI fetches PDF bytes and passes them through JS interop to `pdfToolkitPreview.js`. PDF.js renders a page onto a canvas. Download similarly retrieves bytes and uses a browser `Blob` and temporary object URL.
8. The UI displays output metadata, errors, and status; deletion issues a DELETE request and removes the document from local component state.

### PDF Toolkit HTTP endpoints

| Method | Route | Behavior |
|---|---|---|
| `GET` | `/health` | Returns a simple healthy status. |
| `POST` | `/api/pdf/documents` | Upload a PDF; returns document metadata (`201 Created`). |
| `GET` | `/api/pdf/documents/{id}` | Get document metadata. |
| `GET` | `/api/pdf/documents/{id}/content` | Return PDF bytes for inline preview/download. |
| `GET` | `/api/pdf/documents/{id}/text` | Extract and return PDF text. |
| `DELETE` | `/api/pdf/documents/{id}` | Delete a stored PDF. |
| `POST` | `/api/pdf/operations/merge` | Merge documents; returns immediate result or queued job (`202 Accepted`). |
| `POST` | `/api/pdf/operations/split` | Split a document into requested page groups. |
| `POST` | `/api/pdf/operations/compress` | Rewrite/compress a document. |
| `POST` | `/api/pdf/operations/organize` | Reorder, rotate, remove, or extract pages. |
| `GET` | `/api/pdf/jobs/{id}` | Retrieve a background job's state, results, or error code. |

The operation POST routes use the same immediate-versus-queued behavior described above. Exact response shapes are defined by the records in `Portfolio.Application/PdfToolkit/Contracts/`.

## 6. Mermaid Diagrams

### High-level architecture

```mermaid
flowchart LR
	Browser[Browser]
	Blazor[Hasif_Portfolio\nBlazor Interactive Server]
	Components[Portfolio and PDF components]
	Client[PdfToolkitApiClient\nHttpClient]
	Api[PdfToolkit.Api\nMinimal API endpoints]
	App[Portfolio.Application\nPDF contracts and abstractions]
	Domain[Portfolio.Domain\nModels and service contracts]
	Infra[Portfolio.Infrastructure\nPortfolio and PDF services]
	Processor[PDFsharp processor and PdfPig extractor]
	Stores[In-memory document, queue, and job stores]
	Content[Embedded JSON and Markdown]
	PdfJs[PDF.js in browser]
	Tests[Portfolio.Tests]

	Browser <-->|Blazor circuit| Blazor
	Blazor --> Components
	Components -->|portfolio DI calls| Infra
	Components -->|uses domain models| Domain
	Components --> Client
	Client -->|HTTP| Api
	Api --> App
	Api --> Infra
	App --> Domain
	Infra -->|implements abstractions| App
	Infra -->|uses domain contracts| Domain
	Infra --> Processor
	Infra --> Stores
	Infra --> Content
	Components <-->|JS interop| PdfJs
	Tests --> Infra
	Tests --> App
	Tests --> Domain
```

### PDF request and background-job sequence

```mermaid
sequenceDiagram
	actor User
	participant UI as PdfToolkit.razor
	participant Client as PdfToolkitApiClient
	participant API as PdfToolkit API endpoint
	participant Service as PdfToolkitService
	participant Store as InMemoryPdfStore
	participant Queue as InMemoryPdfOperationQueue
	participant Worker as PdfOperationWorker
	participant Processor as PdfSharpDocumentProcessor

	User->>UI: Upload or request PDF operation
	UI->>Client: UploadAsync / MergeAsync / etc.
	Client->>API: HTTP multipart upload or JSON POST
	API->>Service: UploadAsync / operation
	Service->>Store: Save or retrieve documents
	Service->>Processor: Parse / transform PDF
	alt Operation at or below configured size threshold
		Processor-->>Service: Result bytes
		Service->>Store: Save output
		API-->>Client: 200 OK with document metadata
	else Larger operation
		API->>Queue: Enqueue work item and create job
		API-->>Client: 202 Accepted with job ID
		Worker->>Queue: Dequeue work item
		Worker->>Service: Execute operation
		Service->>Processor: Transform PDF
		Service->>Store: Save output
		Worker->>Worker: Update job as completed or failed
		loop Every second while pending
			UI->>Client: GetJobAsync(jobId)
			Client->>API: GET /api/pdf/jobs/{id}
			API-->>Client: Job status and output metadata
			Client-->>UI: Job response
		end
	end
	UI-->>User: Show result/status; preview or download output
```

### Portfolio content flow

```mermaid
flowchart LR
	Route[Blazor Router] --> Page[Projects or Blog component]
	Page -->|DI interface call| Contract[IProjectService / IBlogService]
	Contract --> Implementation[JsonProjectService / MarkdownBlogService]
	Implementation --> Resource[Embedded JSON / Markdown]
	Implementation -->|Markdown articles| Renderer[MarkdownHtmlRenderer]
	Renderer --> Sanitizer[HtmlSanitizer]
	Implementation --> Model[Project / BlogPostSummary / BlogPost]
	Model --> Page
	Page --> Component[Rendered cards or article]
```

## 7. Libraries, NuGet Packages & Dependencies

| Dependency | Version | Where used | Purpose and rationale |
|---|---:|---|---|
| `Microsoft.NET.Sdk.Web` / ASP.NET Core shared framework | .NET 10 target | UI and API projects | Provides hosting, configuration, DI, HTTP pipeline, Minimal APIs, hosted services, Blazor Server, and `HttpClientFactory`; framework-provided rather than a separately listed NuGet package. |
| `Markdig` | 1.4.0 | `Portfolio.Infrastructure/Services/MarkdownHtmlRenderer.cs` | Converts authored Markdown to HTML with advanced Markdown extensions; HTML input is disabled in the pipeline. A Markdown parser is appropriate for the embedded article content. |
| `HtmlSanitizer` | 9.2.1039 | `MarkdownHtmlRenderer.cs` | Sanitizes generated HTML before it is returned for rendering as `MarkupString`, reducing risk from unsafe HTML/URL content. |
| `PDFsharp` | 6.2.4 | `PdfSharpDocumentProcessor.cs` | Opens and imports PDF pages to count, merge, split, reorganize/rotate, and rewrite/compress content streams. |
| `PdfPig` | 0.1.16 | `PdfPigTextExtractor.cs` | Extracts page text in content order for the text endpoint. It provides text extraction distinct from PDFsharp's page manipulation role. |
| `pdfjs-dist` | 6.5.438 locked; manifest range `^6.5.438` | `Hasif_Portfolio/package.json`, `wwwroot/js/pdfToolkitPreview.js` | Browser-side PDF rendering to canvas and client-side file download. Build target copies `pdf.mjs` and worker module from `node_modules` to `wwwroot/lib/pdfjs`. |
| `Microsoft.NET.Test.Sdk` | 18.10.1 | Test project | Test host and discovery/execution support. |
| `MSTest`, `MSTest.TestAdapter`, `MSTest.TestFramework` | 4.4.1 each | Test project | Test attributes, assertions, adapter/discovery. |
| `FluentAssertions` | 8.11.0 | Test project | Fluent assertions in service/store/processor tests. |
| `NSubstitute` | 6.2.0 | Test project | Test double for `IPdfTextExtractor` in PDF processor tests. |
| Bootstrap CSS | Version not identified in codebase | Referenced as `lib/bootstrap/dist/css/bootstrap.min.css` by `Components/App.razor` | Base stylesheet reference; custom styles and isolated component CSS supply the portfolio presentation. The checked-in `package.json` does not declare Bootstrap. |

Alternatives are not configured in the codebase. Conceptually, a different Markdown processor/sanitizer or PDF library could fill similar roles, but changing them would require verifying output compatibility, API behavior, and security properties. No Entity Framework Core, SQL client, Redis, authentication, or external service package is referenced by these projects; technologies named in portfolio content are not evidence of runtime dependencies.

## Data to Insight

The `/data-to-insight` workspace is integrated into the existing Blazor host. Its contracts and domain records are in `Portfolio.Application/DataToInsight` and `Portfolio.Domain/DataToInsight`; parsing, profiling, deterministic analysis, visualization data, and temporary storage are implemented under `Portfolio.Infrastructure/DataToInsight`. Minimal API routes are defined in the existing `PdfToolkit.Api` source project but mapped only by `Hasif_Portfolio/Program.cs`, not by the standalone PDF Toolkit host. The UI uses a typed same-host HTTP client and a small native-SVG JavaScript module.

Uploads support UTF-8 CSV and `.xlsx`, are subject to configured file/row/column/cell limits, and are retained by a singleton, lock-protected in-memory store. A random workspace GUID must accompany the random dataset GUID on subsequent requests; stored entries expire after 30 minutes by default and are also removed explicitly or when the process exits. No database or new package was introduced. The workspace exports a CSV summary and SVG chart; it does not generate a combined PDF report. See [`docs/learning/data-to-insight.md`](docs/learning/data-to-insight.md) for parsing, profiling, analysis rules, route contracts, flow diagrams, test commands, and limitations.

## 8. Important Technical Concepts

- **Dependency injection:** The UI host registers services in `Program.cs`. Portfolio components depend on `IProjectService`/`IBlogService`, not concrete content readers. PDF API handlers receive services, options, and cancellation tokens through Minimal API parameter binding. The same API composition extension registers implementations for both API hosts.
- **Middleware and request pipeline:** The UI configures exception handling, production HSTS, HTTPS redirection, antiforgery, static assets, PDF endpoints, and Razor components. It excludes `/api/pdf` from the UI's status-code-page re-execution. The API host configures exception handling, status-code pages, antiforgery, and API routes. `PdfApiExceptionHandler` maps known PDF/domain and argument errors to Problem Details and logs unhandled errors before allowing the framework to handle them.
- **Asynchronous work and cancellation:** Page loading, HTTP operations, file copying, storage, and processor contracts use `Task` and generally accept/propagate `CancellationToken`. The UI components cancel lifetime/loading tokens on disposal. Larger PDF transforms use a hosted worker to avoid holding the HTTP request open.
- **Service and abstraction patterns:** Domain interfaces abstract portfolio content. Application interfaces separate PDF processing/storage/queue/job-store contracts from infrastructure implementations. `PdfToolkitService` coordinates PDF use cases; it is a service layer, not a generic repository framework. `IPdfDocumentStore` is the storage abstraction, currently implemented only in memory.
- **Request/response mapping:** PDF endpoint input records in `Portfolio.Application/PdfToolkit/Contracts/PdfOperationRequest.cs` map to command records via `ToCommand()`. `PdfDocument` domain metadata is explicitly mapped to `PdfDocumentResponse` in endpoints. The job endpoint maps status/results into `PdfOperationJobResponse`.
- **Configuration:** `PdfToolkit` settings control upload size, memory cap, retention, file/page/queue limits, and background threshold. `PdfToolkitApi` configures the UI client's base address and client-side upload limits. The API options are validated at registration. Standard ASP.NET Core configuration sources apply; environment-specific files exist but contain only logging configuration. No secrets were identified.
- **Temporary in-memory storage and expiry:** `InMemoryPdfStore` uses a concurrent dictionary, byte accounting, expiry timestamps, and a timer to remove expired items. `InMemoryPdfOperationJobStore` similarly expires job records. `InMemoryPdfOperationQueue` uses a bounded `System.Threading.Channels` channel with a single reader.
- **Error handling and logging:** API errors use typed HTTP results for common not-found/bad-request cases and Problem Details for handled exceptions. The UI catches expected API/network/JS errors and displays user feedback; network or unexpected component failures are logged through `ILogger` where implemented. There is no authentication/authorization layer identified.
- **UI-to-browser integration:** PDF.js is imported as an ES module through `IJSRuntime`; canvas rendering and blob download happen in JavaScript. The component disposes the module and its PDF.js document on teardown.

## 9. Key Implementation Decisions

### Existing decisions

- **Static portfolio content is embedded:** Project and blog source files are assembly resources; runtime does not need a database or content filesystem path. This makes deployment self-contained for largely static content.
- **Server-interactive Blazor:** UI event handlers and service calls run in the server application, with `InteractiveServer` rendering configured in the root component. This gives direct DI access to portfolio services while PDF bytes still cross an HTTP API boundary.
- **PDF operations have a size-based sync/queue split:** Inputs up to the configured default 10 MiB threshold are processed inline; larger jobs use the bounded in-process queue, with clients polling for status.
- **PDF data is bounded and transient:** Defaults are 25 MiB per file, 250 MiB total in-memory PDF content, 10 files per operation, 500 pages, 100 queued operations, and 30-minute retention. Upload size is also applied to Kestrel and multipart limits.
- **PDF rendering is browser-side:** The API returns document bytes, while PDF.js renders the preview in the browser. The browser also creates download blobs.
- **Markdown HTML is sanitized before raw rendering:** `BlogArticle.razor` renders `SanitizedHtml` as `MarkupString`; the infrastructure renderer disables embedded raw HTML in Markdown and sanitizes the generated result.

### Recommendations / potential improvements (not implemented)

- Replace in-memory documents, jobs, and queue with durable/shared implementations if persistence, restart recovery, or multi-instance scaling is required. Current singleton state is lost on process restart and is local to one process.
- Add authentication/authorization, per-user ownership, rate limiting, and operational monitoring if the PDF service is exposed beyond a trusted/demo context. No such mechanisms were identified.
- Add API integration tests and tests for endpoint status/error mappings, queue overflow, job lifecycle, client polling, and UI/API configuration. Current tests focus on infrastructure and content service behavior rather than end-to-end HTTP flows.
- Review resource limits under real workloads: processing materializes byte arrays and can create additional copies; the configured in-memory cap tracks stored document bytes, not all transient upload/processing allocations.
- Consider a retry/backoff or push notification strategy for job polling if usage grows. Current UI polling is fixed at one-second intervals.
- Ensure deployment configuration points `PdfToolkitApi:BaseAddress` to the intended API host and that browser-facing URLs, TLS certificates, and API availability match the chosen hosting topology.

## 10. Limitations & Potential Improvements

- **No database persistence:** PDF documents and job state live only in process memory and expire. Portfolio JSON/Markdown is embedded and requires a rebuild/redeployment to update.
- **Standalone vs embedded API topology:** The API has its own executable profile (`PdfToolkit.Api/Properties/launchSettings.json`) and is also mapped into the Blazor UI process. `Hasif_Portfolio/appsettings.json` points its client to the UI's default HTTPS port. Separate deployments must configure the API base address and ensure the UI and API use the same PDF store instance/process for an upload-to-operation workflow.
- **PDF operation queue is not durable or distributed:** It has one worker reader and bounded capacity. A full queue returns HTTP 503; pending work is not recovered after process termination.
- **Feature language is bounded by the implementation:** Compression rewrites PDF content streams and may not reduce every file size; it is not a general image/content optimizer. The UI lets users change page order, rotate, remove, and extract via organization; no thumbnail grid or extracted-text interface is exposed in the PDF component, although `GET /api/pdf/documents/{id}/text` exists.
- **API protection:** No authentication/authorization policies or per-user document access controls were identified. Uploaded documents are addressed by GUIDs and held in shared process memory until expiry/removal.
- **Data validation scope:** Upload checks file length and PDF signature, and the processor attempts to parse the document. Operation commands validate key page/count constraints, but this is not a database-backed validation pipeline. Additional endpoint-level request validation may be appropriate as API usage expands.
- **Tests:** Existing tests cover embedded project data, Markdown rendering/sanitization, in-memory PDF store behavior, and PDFsharp transformations. Dedicated Minimal API integration tests, worker/queue/job-store tests, and UI workflow tests were not identified.
- **Build asset prerequisite:** The UI build target copies PDF.js files from `Hasif_Portfolio/node_modules`; the repository includes a package manifest and lockfile, so frontend dependencies must be restored before builds that require those assets. Bootstrap is referenced under `wwwroot/lib`, but its source/version is not identified in the project manifest.
- **Demonstration pages:** `/counter` and `/weather` are template/demo components. `Weather.razor` generates sample data in memory; no weather API or external service is called.

### Run and verify

From the repository root, with the .NET 10 SDK and the npm dependencies already available:

```powershell
dotnet run --project .\Hasif_Portfolio\Hasif_Portfolio.csproj
```

The UI launch profile uses `https://localhost:7255`, and its default `PdfToolkitApi:BaseAddress` targets that same host, where the PDF endpoints are also mapped. Visit `/`, `/projects`, `/blog`, and `/pdf-toolkit`. On the PDF page, upload a small PDF, preview pages, run an operation, and download an output to exercise the UI-to-API path.

Run the current automated test project with:

```powershell
dotnet test .\Hasif_Portfolio.slnx
```

The PDF API can alternatively be run as a separate process using its launch profile (`http://localhost:5050` / `https://localhost:7031`). If doing so, configure the UI's `PdfToolkitApi:BaseAddress` to the standalone API URL and keep requests for a workflow on that same API instance. `PdfToolkit.Api/PdfToolkit.Api.http` provides example request shapes for the documented endpoints.
