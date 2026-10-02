# Phase 3 Step 2: Projects Showcase

## Purpose and Responsibilities

The `/projects` route presents project data through a reusable card component. The UI requests data through the `IProjectService` contract in Core and does not read files directly. Infrastructure supplies a JSON-backed implementation using data embedded in its assembly, which keeps loading independent of the current working directory.

| File | Responsibility | Dependency direction |
| --- | --- | --- |
| `Portfolio.Core/Models/Project.cs` | Immutable project data model | Domain only |
| `Portfolio.Core/Services/IProjectService.cs` | Async list and ID lookup contract, including cancellation | Domain only |
| `Portfolio.Infrastructure/Data/projects.json` | Deterministic sample project data | Embedded by Infrastructure |
| `Portfolio.Infrastructure/Services/JsonProjectService.cs` | Deserializes embedded data and validates lookup IDs | Implements Core contract |
| `Hasif_Portfolio/Program.cs` | Registers the service at the web-host composition root | Maps Infrastructure implementation to Core contract |
| `Hasif_Portfolio/Components/Pages/Projects.razor` | Loads and displays the `/projects` page, including loading, empty, and error states | Depends on `IProjectService` |
| `Hasif_Portfolio/Components/Pages/ProjectCard.razor` | Renders one project and its technology tags and optional links | Depends on Core `Project` |
| `Hasif_Portfolio/Components/Layout/NavMenu.razor` | Adds route-aware Projects navigation | Blazor routing |
| `Test/Portfolio.Tests/JsonProjectServiceTests.cs` | Verifies data retrieval and lookup validation | Tests Infrastructure implementation |

## Architecture and Data Flow

```text
[User navigates to /projects]
			 |
			 v
[Blazor Router matches Projects.razor]
			 |
			 v
[MainLayout renders the route into @Body]
			 |
			 v
[Projects.razor requests IProjectService.GetAllAsync]
			 |
			 v
[DI resolves JsonProjectService]
			 |
			 v
[Infrastructure deserializes embedded Data/projects.json]
			 |
			 v
[Projects.razor renders one ProjectCard per Core Project]
```

```text
Hasif_Portfolio (composition root) ---> IProjectService (Portfolio.Core)
				 |                                  ^
				 | registers                          | implements
				 v                                  |
	   JsonProjectService (Portfolio.Infrastructure) --- uses ---> Portfolio.Core.Models.Project
```

The Blazor host is the composition root and registers the concrete implementation. UI components only inject the Core interface. Infrastructure references Core; Core has no infrastructure or UI dependency. Project JSON is embedded as an assembly resource so deployment and execution do not require a hard-coded disk path.

## Retrieval Behavior

- `GetAllAsync` asynchronously deserializes the bundled JSON and forwards the cancellation token.
- `GetByIdAsync` rejects a null or whitespace ID and compares IDs without case sensitivity.
- An ID that is not present returns `null`.
- Razor encodes project text by default; optional URLs are rendered as links only when present, with `noopener noreferrer` for new tabs.
- The page logs unexpected load failures, shows a user-facing error state, and cancels its outstanding request when disposed.

## Tests

`JsonProjectServiceTests` uses the existing MSTest project and deterministic embedded data. It verifies list retrieval, case-insensitive matching, not-found behavior, and null/whitespace argument validation. No package installation or network access is required.

From the repository root in PowerShell:

```powershell
dotnet build Hasif_Portfolio.slnx --configuration Release
dotnet test Test/Portfolio.Tests/Portfolio.Tests.csproj --configuration Release
```

## Manual UI Verification

Run the application with:

```powershell
dotnet run --project Hasif_Portfolio/Hasif_Portfolio.csproj
```

Open the local URL printed by the command and verify:

- `/projects` displays all embedded sample projects, their descriptions, and technology tags.
- The Projects navigation link is active only at `/projects` and closes the mobile menu when selected.
- The responsive layout changes to one card column on narrow screens without horizontal overflow.
- Project/source links are omitted when their URLs are not configured.
- The existing Home route and shared layout remain intact.

