# Data to Insight

## Purpose and place in the portfolio

Data to Insight is a temporary, deterministic analytics workspace available at `/data-to-insight` in the existing Hasif_Portfolio Blazor Server application. A visitor can upload one `.csv` or `.xlsx` file, inspect a preview and profile, review rule-based observations, and create or download a chart. It is an enhancement to the portfolio, not a separate application. The existing landing page, Projects page, and PDF Toolkit remain in place.

The MVP does not use an LLM, database, or permanent dataset storage. Uploaded content and derived profile/analysis data are held in process memory until explicitly deleted or expired.

## Architecture and responsibilities

- **Portfolio.Domain/DataToInsight**: immutable records for datasets, profiles, insights, visualization configuration/results, enums, and the feature exception. These have no infrastructure dependency.
- **Portfolio.Application/DataToInsight**: options, API/use-case contracts, and interfaces for importing, profiling, analysis, visualization, orchestration, and storage.
- **Portfolio.Infrastructure/DataToInsight**: CSV/XLSX readers, table/header construction, profiling, deterministic analysis, chart recommendations/point generation, orchestration, and the in-memory store.
- **PdfToolkit.Api**: shared API hosting/composition code and Minimal API endpoint implementation. The Data to Insight route mapping is called by the existing Blazor host; it is deliberately not mapped by the standalone PDF Toolkit host.
- **Hasif_Portfolio**: the `/data-to-insight` interactive workspace, same-host typed HTTP client, and SVG/download JavaScript module.
- **Test/Portfolio.Tests**: MSTest tests for import, profiling, analysis, visualization, storage, and portfolio project data.

### High-level architecture

```mermaid
flowchart LR
	Visitor[Visitor] --> UI[Hasif_Portfolio Blazor workspace]
	UI --> Client[DataToInsightApiClient]
	Client --> API[Embedded Minimal API routes]
	API --> App[Portfolio.Application contracts]
	App --> Domain[Portfolio.Domain models]
	App --> Infra[Portfolio.Infrastructure services]
	Infra --> Store[(Singleton in-memory dataset store)]
	Infra --> Parser[CSV and XLSX readers]
	UI --> JS[SVG chart and download module]
```

The HTTP client follows the existing PDF Toolkit integration pattern and targets `PdfToolkitApi:BaseAddress` (checked-in default `https://localhost:7255/`). Since the endpoint is embedded, that setting must resolve to the same running portfolio host. An in-process direct-call alternative was not introduced so the workspace can use the existing typed-client and API error-handling conventions consistently.

## Upload-to-analysis workflow

1. The workspace accepts one `.csv` or `.xlsx` file and checks the extension before upload.
2. The typed client streams the browser file with a configured maximum size to `POST /api/data-insight/datasets`.
3. The server validates the byte limit and content signature/format. CSV is decoded as strict UTF-8 and parsed with quoted-field support. XLSX is read as a ZIP package; the first worksheet and shared strings are streamed as XML, while workbook/style metadata is size-limited.
4. The table builder determines whether the first row is a header (or creates `Column N` headings for an all-typed first row), repairs blank/duplicate names, and validates row, column, and cell limits.
5. The importer creates a dataset with a random dataset ID and workspace ID. The profiler calculates row/column counts, duplicate rows, missing counts/percentages, unique values, numeric min/max/mean/median/population standard deviation, date bounds, and up to ten common categorical/boolean/mixed values per column.
6. The singleton store checks estimated capacity and retains the dataset until deletion or expiry. The API returns a summary with the IDs and expiry time.
7. The UI requests a bounded preview, profile, analysis, and visualization recommendations. Analysis is deterministic; it does not call an AI service.

### Upload-to-analysis sequence

```mermaid
sequenceDiagram
	actor User
	participant UI as Blazor workspace
	participant Client as Typed HTTP client
	participant API as Embedded Minimal API
	participant Import as Import and profile services
	participant Store as In-memory store
	User->>UI: Select CSV or XLSX
	UI->>Client: Upload file with size bound
	Client->>API: POST /api/data-insight/datasets
	API->>Import: Validate and parse bytes
	Import->>Import: Build table and compute profile
	Import->>Store: Save dataset with workspace ID and expiry
	Store-->>API: Dataset summary
	API-->>Client: 201 Created
	Client-->>UI: Dataset ID, workspace ID, expiry
	UI->>Client: Request preview, profile, insights, recommendations
	Client->>API: GET/POST dataset resources
	API->>Store: Verify workspace and dataset IDs
	API-->>UI: Bounded results
```

## Parsing and validation

Only `.csv` and `.xlsx` are supported; legacy `.xls`, macro-enabled workbooks, and other formats are rejected. The workbook reader processes the first worksheet. DTD processing is prohibited, metadata XML and total expanded workbook size are bounded, and rows/columns/cells are checked against configured limits. Parsing honors cancellation during long row scans.

CSV input must be UTF-8. Quoted commas, escaped quotes, and embedded newlines are supported; malformed quotes, inconsistent extra columns, empty files, missing headers, unsupported extensions, and a mismatch between `.csv`/`.xlsx` extension and actual content produce a validation error. Leading/trailing whitespace is trimmed from field values. Empty values are treated as missing. Header inference is heuristic: if every first-row value resembles a number, date, or boolean, synthetic `Column N` headings are used; otherwise the first row is treated as headings.

Default limits in `Hasif_Portfolio/appsettings.json` are 10 MiB per file, 50,000 data rows, 100 columns, 1,000,000 cells, 100 stored datasets, 128 MiB estimated stored memory, 100 preview rows, and 2,000 chart points. XLSX expanded content is separately bounded by the reader. These limits can be changed through the `DataToInsight` configuration section; options are validated during API composition.

## Profiling and deterministic analysis

Column type inference classifies values as empty, numeric, date, boolean, categorical, or mixed. Numeric and date parsing uses invariant culture. Missing-value percentages are calculated against data rows. Duplicate rows use an exact, ordered cell-value comparison. Frequency lists include at most the ten most frequent values, with deterministic tie ordering.

The analysis service applies fixed rules:

- Numeric ranges and averages come from the numeric profile.
- Potential outliers are values outside the 1.5×IQR fences, only when at least four numeric values exist.
- Category insights report the most frequent value.
- Date trends compare the average in the earlier and later halves of date-sorted valid observations, require at least four observations, and are reported only for a change of at least 10% when a percentage can be calculated.
- Pearson correlation is calculated for numeric pairs with at least three paired values and reported only when its absolute value is at least 0.7. Descriptions explicitly state that correlation does not imply causation.
- Missing cells and exact duplicate rows can produce data-quality insights.

Pairwise date/numeric and numeric/numeric candidate work shares the configurable `MaximumAnalysisPairs` limit (default 100). All results are deterministic for the same dataset and rules; findings are descriptive and are not causal claims.

## Visualization recommendations and rendering

Recommendations use detected column types: date plus numeric suggests a line chart; categorical/mixed plus numeric suggests a bar chart; a category can suggest a doughnut chart; numeric columns can suggest a histogram; and two numeric columns can suggest a scatter plot. At most eight recommendations are returned. The user can change chart type, axes/category, optional group column, and title.

The backend validates that selected columns exist and that values match chart requirements. Bar charts aggregate numeric values by mean or count rows when no value column is selected. Doughnut charts require non-negative values when a numeric value is selected. Line/scatter results are sampled to the configured point maximum; categorical charts are limited to 50 points and histograms to 20 bins.

`DataVisualizationService` returns a `VisualizationResult` containing the configuration, axis labels, and bounded points. `dataToInsightCharts.js` renders responsive SVG with SVG `<title>` tooltips and optional legends. It replaces the existing chart contents on each render, clears the chart on reset, and creates a short-lived Blob URL only when downloading. SVG export is client-side; the backend also offers a CSV analysis-summary export. There is no PDF report export in this MVP.

### Visualization request flow

```mermaid
sequenceDiagram
	actor User
	participant UI as Blazor workspace
	participant Client as Typed HTTP client
	participant API as Embedded Minimal API
	participant Service as DataVisualizationService
	participant JS as SVG module
	User->>UI: Choose recommendation or customize axes/type/title
	UI->>Client: GenerateVisualizationAsync
	Client->>API: POST /api/data-insight/datasets/{id}/visualizations
	API->>Service: Validate config and build bounded points
	Service-->>API: VisualizationResult
	API-->>UI: Result JSON
	UI->>JS: renderChart(container, result)
	JS-->>User: Replace container with responsive SVG
```

### Backend-to-frontend request flow

```mermaid
flowchart LR
	Component[DataToInsight.razor] --> TypedClient[DataToInsightApiClient]
	TypedClient -->|HTTP to configured same host| Route[MapDataToInsightEndpoints]
	Route --> Orchestration[DataInsightService]
	Orchestration --> Contracts[Application interfaces]
	Contracts --> Services[Infrastructure implementations]
	Services --> TemporaryStore[In-memory store]
	Route -->|JSON, Problem Details, or CSV bytes| TypedClient
	TypedClient --> Component
	Component -->|VisualizationResult only| JS[SVG render/download module]
```

## Temporary data lifecycle and isolation

`InMemoryDatasetStore` is registered as a singleton because separate API requests must see the same dataset during the workspace lifetime. A lock protects dictionary updates, retrieval, deletion, expiration cleanup, and aggregate estimated-byte accounting. Store lookups require both the dataset GUID and its workspace GUID; an unknown or mismatched pair is returned as not found. The upload creates random GUIDs when no workspace ID is supplied, and the UI sends the returned workspace ID on later requests.

Stored datasets expire after 30 minutes by default. A `TimeProvider` timer periodically removes expired entries, and reads/writes also remove expired entries. The user can explicitly clear the dataset, which deletes it from memory immediately. A configured dataset count and estimated-memory cap prevent unbounded retained storage. The estimate accounts for uploaded size, rows, columns, cell references/strings, and cached profile information; it is a capacity guard, not an exact measurement of CLR process memory. Temporary parser and HTTP allocations exist in addition to the retained-store estimate.

Workspace IDs are capability-like random identifiers, not authentication. There is no account-level authorization, durable recovery, or cross-process sharing. Do not expose this unauthenticated demo endpoint as a multi-tenant production service without adding identity, authorization, rate limiting, and deployment-specific protection.

## API endpoints

All routes are hosted by the existing Blazor application under `/api/data-insight/datasets` and use the `X-Data-Insight-Workspace` header for workspace-scoped operations (upload may omit it to create a workspace).

| Method | Route | Purpose | Typical result |
|---|---|---|---|
| `POST` | `/api/data-insight/datasets` | Upload, parse, profile, and store a dataset | `201 Created` with `DatasetSummary` |
| `GET` | `/api/data-insight/datasets/{id}` | Get dataset summary | Summary or `404` |
| `GET` | `/api/data-insight/datasets/{id}/preview` | Get bounded rows and column headings | `DatasetPreview` or `404` |
| `GET` | `/api/data-insight/datasets/{id}/profile` | Get data profile | `DatasetProfile` or `404` |
| `POST` | `/api/data-insight/datasets/{id}/analysis` | Run deterministic analysis | Insights or `404` |
| `GET` | `/api/data-insight/datasets/{id}/insights` | Get deterministic insights | Insights or `404` |
| `GET` | `/api/data-insight/datasets/{id}/visualizations/recommendations` | Get chart suggestions | Configurations or `404` |
| `POST` | `/api/data-insight/datasets/{id}/visualizations` | Validate a chart request and generate points | `VisualizationResult`, `400`, or `404` |
| `GET` | `/api/data-insight/datasets/{id}/export` | Download a CSV summary of profile and insights | CSV or `404` |
| `DELETE` | `/api/data-insight/datasets/{id}` | Delete the dataset and its derived in-memory data | `204` or `404` |

Common errors use `ProblemDetails`; import and chart-validation errors include stable feature error codes internally and useful user-facing messages. Upload logging does not include file contents. Request cancellation is passed into upload, parsing, profiling, analysis, visualization, and storage operations where supported.

## Dependency injection and dependencies

`PdfToolkitHostingExtensions.AddPdfToolkitApi()` validates and registers `DataInsightOptions`, `TimeProvider.System`, the singleton `IDataSetStore`, and the import, profile, analysis, visualization, and orchestration implementations. The Blazor host calls `MapDataToInsightEndpoints()` in `Program.cs`; the standalone PDF Toolkit host does not map these feature routes.

No NuGet or npm package was added for this feature. CSV parsing uses framework APIs; XLSX uses `System.IO.Compression` and `System.Xml`; charts are drawn with native SVG through JavaScript. Existing application dependencies and the existing PDF Toolkit setup remain unchanged.

## Running, using, and testing

With the .NET 10 SDK and the repository's existing frontend assets available, run from the repository root:

```powershell
dotnet run --project .\Hasif_Portfolio\Hasif_Portfolio.csproj
```

Open `https://localhost:7255/data-to-insight` (or the URL shown by the selected launch profile). Upload one CSV/XLSX file, inspect the preview/profile/insights, choose a recommendation or customize a chart, and use **Export summary**, **Download SVG**, or **Clear dataset**. The API client's configured base address must point to this same application host.

The MSTest suite lives in `Test/Portfolio.Tests` and covers parsing/import validation, profile calculations, deterministic insight rules and workload limits, chart recommendations/configuration, in-memory isolation/expiry/capacity, and portfolio project entries. Run the full suite with:

```powershell
dotnet test .\Hasif_Portfolio.slnx
```

## Limitations and future work

- XLSX reads only the first worksheet and supports `.xlsx`, not `.xls` or macro-enabled formats.
- Header inference is heuristic and can mistake a header row containing only typed-looking values for data.
- The workspace retains its returned IDs in the active Blazor component. Refreshing/navigating away loses the UI's reference; the dataset remains only until expiry or process shutdown unless the user deletes it first.
- The store is in-process; restart removes all data, and multiple application instances do not share workspaces.
- The memory cap is an estimate and does not account exactly for all transient allocations.
- Chart rendering is a compact built-in SVG renderer, not a full charting package; large charts are sampled/aggregated and may omit detail.
- Export supports summary CSV and chart SVG, not a combined PDF report.
- There is no authentication, saved dashboard, AI explanation, or persistent report feature.

Power BI integration, additional formats, conversational AI, reminders, saved dashboards, and persistent reports remain future enhancements and are not implemented here.
