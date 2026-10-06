# Phase 3 Step 3: Markdown Blog

## Responsibilities

- `Blog.razor` presents the `/blog` index and links each post to its slug route.
- `BlogArticle.razor` loads one post from the route parameter, handles loading, unavailable, and not-found states, and renders only the sanitized HTML returned by the service.
- `IBlogService` defines the UI-facing contract for listing posts and retrieving a post by slug.
- `MarkdownBlogService` reads bundled metadata and Markdown resources in Infrastructure, validates slugs, and delegates rendering.
- `MarkdownHtmlRenderer` converts Markdown with Markdig, disables raw HTML parsing, and sanitizes the generated HTML with HtmlSanitizer.
- `blog-posts.json` contains the post metadata; each Markdown file contains the article body. Both are embedded resources, so runtime content loading does not depend on a machine-specific file path.

## Request and rendering flow

```text
[Reader selects Blog in NavMenu]
			  |
			  v
[Blazor Router matches /blog]
			  |
			  v
[Blog.razor calls IBlogService.GetAllAsync]
			  |
			  v
[MarkdownBlogService reads embedded metadata]
			  |
			  v
[Blog.razor displays linked post summaries]

[Reader opens /blog/{slug}]
			  |
			  v
[Router matches the constrained slug route]
			  |
			  v
[BlogArticle.razor calls IBlogService.GetBySlugAsync]
			  |
			  v
[MarkdownBlogService reads bundled Markdown]
			  |
			  v
[Markdig converts Markdown; raw HTML is disabled]
			  |
			  v
[HtmlSanitizer removes unsafe HTML and URL attributes]
			  |
			  v
[BlogArticle renders sanitized HTML]
```

## HTML safety

Markdown source is not trusted HTML. Markdig generates the markup, with raw HTML input disabled, and HtmlSanitizer applies an allowlist-based sanitization pass to the generated output. The UI receives the sanitized string from `IBlogService`; it does not parse Markdown or invoke the sanitizer itself. `MarkupString` bypasses Blazor's normal text encoding, so it is used only for `BlogPost.SanitizedHtml`, never for raw Markdown or metadata. Keep that data flow intact if the source later changes from bundled content to user-authored posts.

The slug route accepts only lowercase letters, digits, and hyphens. Infrastructure also validates slug values against the same restricted shape before looking up a bundled resource, preventing a route value from being used as an arbitrary resource path.

## Verification

From the solution root, run:

```powershell
dotnet build .\Hasif_Portfolio.slnx
dotnet test .\Test\Portfolio.Tests\Portfolio.Tests.csproj
```

Run the Blazor application and check `/blog`, an existing article such as `/blog/safe-markdown-rendering`, and an unknown valid slug such as `/blog/missing-article`. The first should list posts, the second should render formatted content, and the last should show the not-found state. The tests cover metadata ordering, article retrieval, missing/invalid slugs, and removal of unsafe HTML and URL schemes.
