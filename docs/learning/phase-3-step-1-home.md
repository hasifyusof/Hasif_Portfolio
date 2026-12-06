# Portfolio Update: Home, Experience, and Projects

## Executive Summary & Architectural Role

The root route presents Muhammad Hasif Bin Yusof's resume-aligned professional profile. The existing Router resolves `/`, `MainLayout` provides the shared shell, and `Home.razor` renders the hero and resume sections into `@Body`. Project content continues to use `IProjectService` and the embedded JSON infrastructure resource.

## Component & File Inventory

| File | Responsibility | Dependency direction |
| --- | --- | --- |
| `Hasif_Portfolio/Components/Pages/Home.razor` | Hero, about, experience, skills, education, certifications, and contact sections | Blazor presentation; no infrastructure dependency |
| `Hasif_Portfolio/Components/Pages/Home.razor.css` | Responsive, isolated presentation and reduced-motion handling | Scoped to Home |
| `Hasif_Portfolio/Components/Layout/NavMenu.razor` | Route and section navigation with mobile menu state | Blazor navigation and event dispatch |
| `Hasif_Portfolio/Components/Layout/MainLayout.razor` | Shared sidebar, top bar, routed `@Body`, and error UI | Hosts the routed page |
| `Hasif_Portfolio/Components/Pages/Projects.razor` | Loads featured projects through `IProjectService` | Portfolio Core abstraction and Infrastructure implementation |
| `Portfolio.Infrastructure/Data/projects.json` | Embedded structured project content | Infrastructure data source |
| `Portfolio.Core/Models/Project.cs` | Project model including status and source/demo links | Domain model |

## Navigation and Render Flow

```text
[Navigation link]
		|
		v
[Blazor NavigationManager]
		|
		v
[Routes.razor Router]
		|
		v
[RouteView -> MainLayout -> @Body]
		|
		v
[Home.razor or Projects.razor]
```

Fragment links such as `/#experience` and `/#skills` scroll to semantic sections on the Home page. The Projects route remains an existing data-backed page. Contact actions use the confirmed email, LinkedIn, and GitHub destinations; no `/contact` route was fabricated.

## Content and Safety Decisions

- Unverified certification titles, dates, and credential URLs are not listed individually.
- The Personalized Job Assistant is marked Completed; no live demo or repository URL is invented.
- The Personal Developer Dashboard is marked In Development and links to the repository only when the repository is confirmed.
- The Exact Asia role remains explicitly frontend-focused and does not claim API or deployment ownership.
- No high-school or leadership/extracurricular content was added.

## How to Run & Verify

```powershell
dotnet build Hasif_Portfolio.slnx --configuration Release
dotnet test Test/Portfolio.Tests/Portfolio.Tests.csproj --configuration Release
dotnet run --project Hasif_Portfolio/Hasif_Portfolio.csproj
```

Verify the Home sections, responsive navigation, project statuses, links, and metadata at desktop and mobile widths.
