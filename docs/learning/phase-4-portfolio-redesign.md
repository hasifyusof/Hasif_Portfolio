# Portfolio redesign: Figma-inspired Blazor frontend

## Design and architecture

The existing Blazor Server application remains the host and router. `MainLayout` hosts the responsive navigation, routed page, and shared footer. The home route composes editorial profile sections with a reusable `ProjectGallery`; the `/projects` route uses the same gallery and `IProjectService`. Project data remains in Infrastructure's embedded JSON. The existing PDF Toolkit route, API client, endpoints, and processing services remain in place.

```text
Browser
  -> Routes.razor
	-> MainLayout
	  -> NavMenu
	  -> Home.razor -> ProjectGallery -> IProjectService -> embedded projects.json
	  -> Projects.razor -> ProjectGallery -> IProjectService
	  -> PdfToolkit.razor -> IPdfToolkitApiClient -> existing PDF API
	  -> SiteFooter
```

## Design decisions

- Use the selected Figma homepage as visual direction: near-black canvas, generous spacing, large centered typography, fine charcoal borders, rounded navigation/cards, a two-column project gallery, and a framed contact banner.
- Reuse the locally stored abstract-flow artwork from the selected Figma frame for the hero and contact banner. Keep the hero visual decorative and preserve the original mask proportions.
- Keep project text and links backed by existing project records; add the PDF Toolkit as a project linking to its existing `/pdf-toolkit` route. Do not invent project screenshots or certification details.
- Use scoped CSS and native `<details>` disclosure controls for technical expertise; avoid new JavaScript frameworks and package dependencies.
- Preserve blog, education, experience, and existing contact routes/content while applying shared dark surfaces and responsive typography.

## Verification

```powershell
dotnet build Hasif_Portfolio.slnx --configuration Release
dotnet test Test\Portfolio.Tests\Portfolio.Tests.csproj --configuration Release
```

Manually inspect `/`, `/projects`, `/pdf-toolkit`, `/blog`, and a blog article at desktop, tablet, and mobile widths. Verify anchor navigation, the project gallery's loading/error behavior, PDF upload/preview/operations/download/delete, keyboard focus, and reduced-motion behavior.
