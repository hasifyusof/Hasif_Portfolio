# Phase 3 Step 1: Home View

## Executive Summary & Architectural Role

The root route presents Muhammad Hasif bin Yusof’s portfolio introduction, software engineering and cloud/systems focus, and calls to action. It remains a presentation-only Blazor page: the existing Router resolves `/`, `MainLayout` provides the shared shell, and the Home component renders into `@Body`. This step does not implement the `/projects` or `/contact` destinations; those are links for their separately gated steps.

## Component & File Inventory

| File | Responsibility | Dependency direction |
| --- | --- | --- |
| `Hasif_Portfolio/Components/Pages/Home.razor` | Root route, hero, overview cards, and semantic section landmarks | Blazor presentation; no infrastructure dependency |
| `Hasif_Portfolio/Components/Pages/Home.razor.css` | Responsive, isolated Home page presentation | Scoped to Home |
| `Hasif_Portfolio/Components/Layout/MainLayout.razor` | Shared sidebar, top bar, routed `@Body`, and error UI | Hosts the routed page |
| `Hasif_Portfolio/Components/Layout/MainLayout.razor.css` | Responsive desktop sidebar/topbar and content flow | Scoped to MainLayout |
| `Hasif_Portfolio/Components/Layout/NavMenu.razor` | Exact-match Home link, section links, and mobile menu state | Blazor navigation and event dispatch |
| `Hasif_Portfolio/Components/Layout/NavMenu.razor.css` | Sidebar/mobile navigation presentation | Scoped to NavMenu |
| `Hasif_Portfolio/Components/Routes.razor` | Matches route data and assigns `MainLayout` as the default layout | Blazor routing infrastructure |
| `Hasif_Portfolio/Components/App.razor` | Loads application styles and renders `Routes` | Application document shell |

## Navigation and Render Flow

```text
[User opens / or activates Home NavLink]
				 |
				 v
[Blazor NavigationManager handles client-side route navigation]
				 |
				 v
[Routes.razor Router matches / to Pages/Home.razor]
				 |
				 v
[RouteView selects Layout.MainLayout as the default layout]
				 |
				 v
[MainLayout renders the sidebar/topbar and injects Home into @Body]
				 |
				 v
[Home receives parameters, initializes, and renders its component tree]
```

The Home `NavLink` uses `Match="NavLinkMatch.All"`, so it is active at `/` and not on a different route. The mobile navigation button changes component state through Blazor's `@onclick` handler; section and route links close the expanded menu.

## Route Navigation and In-Page Anchors

Blazor client-side route navigation changes the URI path and lets `Router` select a page. `NavLink` participates in this route matching and active-state behavior. The portfolio and contact calls to action point to `/projects` and `/contact`, but their route features are intentionally not part of this step.

A fragment link such as `/#expertise` or `/#focus` identifies a semantic landmark on the Home page. The browser scrolls to the matching element; the fragment itself does not define or implement another Blazor page. The section landmarks also support direct linking and keyboard-accessible navigation.

## Design and Component Notes

The Home page is static, so it requires no injected service, component parameters, or child-to-parent callbacks. The navigation component uses a local boolean and `EventCallback`-style Blazor event dispatch (`@onclick`) for the responsive menu; it does not manipulate the DOM directly or attach unmanaged event handlers. CSS isolation keeps page and shell presentation with their respective components.

## How to Run & Verify

From the repository root in PowerShell:

```powershell
dotnet build Hasif_Portfolio.slnx --configuration Release
dotnet run --project Hasif_Portfolio/Hasif_Portfolio.csproj
```

Open the local URL printed by `dotnet run` and verify:

- `/` shows the new Home page inside the existing sidebar/topbar shell.
- Home is active only when the current route is exactly `/`.
- The Explore links scroll to the Expertise and Current focus sections.
- The projects and contact calls to action point to `/projects` and `/contact`; those features are not implemented in this step.
- At narrow viewport widths, the navigation button opens and closes the menu; at desktop widths, the sidebar navigation remains visible.
- The hero and overview cards remain readable without horizontal overflow at mobile, tablet, and desktop widths.
