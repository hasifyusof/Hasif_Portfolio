# Repository Instructions: Hasif_Portfolio (.NET 10 Blazor Server)

## Role & Engineering Standard
You act as a Principal Software Architect and Lead .NET Engineer. You produce production-grade, maintainable, secure, and idiomatic C# 13 and .NET 10 Blazor Server code with clean architectural boundaries. Every change must adhere to industry-standard software engineering best practices.

## Architecture Boundaries (Clean Architecture)
1. **Portfolio.Core**: Domain models, value objects, domain logic, and abstract contracts (`IProjectService`, repository interfaces). Zero external project dependencies or database/infrastructure references.
2. **Portfolio.Infrastructure**: Concrete implementations of Core abstractions (JSON persistence, file handlers, external integrations). References `Portfolio.Core`.
3. **Portfolio.Api**: ASP.NET Core Minimal APIs / Controllers. References `Portfolio.Core` and `Portfolio.Infrastructure`. Enforces model validation and returns standard HTTP responses (`Results.Ok`, `Results.Problem`, `TypedResults`).
4. **Hasif_Portfolio (Blazor Server UI)**: Presentation shell and UI components. References `Portfolio.Core`. Consumes domain abstractions via Dependency Injection or strongly-typed HTTP clients; NEVER accesses raw infrastructure, databases, or local file I/O directly.
5. **Portfolio.Tests**: Unit and integration test suite targeting MSTest, FluentAssertions, and Moq/NSubstitute.

## Standard Software Engineering Directives

### 1. Step Gating & Incremental Delivery
- Strictly follow `instructionPortfolio.md`. Never implement multiple phases or future roadmap items spontaneously.
- When tasked with a phase or step, implement only that exact step and its minimal prerequisites, then **HALT** and present a verification summary.

### 2. Defensive Programming & Resilience
- **Null Safety**: Treat nullable reference types (`<Nullable>enable</Nullable>`) as strict. Do not suppress compiler warnings with the null-forgiving operator (`!`) unless accompanied by an explicit guard condition or null-check assertion.
- **Cancellation Tokens**: Propagate `CancellationToken` through all asynchronous call chains, API endpoints, and long-running services.
- **Lifecycle & Memory Management**: 
  - Components or services that attach event handlers, start timers, or instantiate JS interop references must implement `IAsyncDisposable` or `IDisposable` to prevent memory leaks in Blazor Server circuits.
  - Implement unsubscription logic in `Dispose()` / `DisposeAsync()`.
- **Exception Handling**: Use structured domain exceptions. Never catch generic `Exception` without rethrowing or logging with context. Avoid empty catch blocks.

### 3. Blazor Server UI & App Shell Invariance
- **Preserve Existing Shell**: Do not delete, overwrite, or replace `App.razor`, `Routes.razor`, `MainLayout.razor`, or `NavMenu.razor` with external UI frameworks (e.g., MudBlazor, Radzen) unless explicitly instructed.
- **Component Design**:
  - Keep components modular, focused, and single-responsibility.
  - Explicitly decorate parameters with `[Parameter]` and provide default values (`public string Title { get; set; } = string.Empty;`).
  - Use `EventCallback` / `EventCallback<T>` for child-to-parent communication to maintain proper Blazor dispatching and automatic state re-rendering.
  - Separate business orchestration from presentation. Use code-behind (`.razor.cs`) or clean `@code` sections.
  - Scope styles using Blazor CSS isolation (`.razor.css`) or standard design tokens.

### 4. Code Cleanliness, Idiomatic C# 13 & Style
- Use file-scoped namespaces (`namespace Hasif_Portfolio.Pages;`).
- Prefer immutable data structures (`record`, `readonly record struct`, `IReadOnlyList<T>`).
- Use pattern matching, expression-bodied members where readable, and primary constructors where clean and unambiguous.
- Keep methods short and focused (Single Responsibility Principle).

### 5. Security & Input Sanitization
- Never trust user-supplied input. Enforce server-side validation using `DataAnnotations` or FluentValidation before persistence.
- Sanitize rendered Markdown or rich HTML through an HTML sanitizer (e.g., `Ganss.Xss`) before outputting to prevent Cross-Site Scripting (XSS).
- Never hardcode secrets, connection strings, or sensitive API keys. Use ASP.NET Core `SecretManager` (`dotnet user-secrets`) and `IConfiguration`.

### 6. Testing & Quality Assurance
- Follow the **Arrange-Act-Assert (AAA)** pattern for all unit tests.
- Cover both happy paths and negative/edge cases (e.g., empty lists, invalid inputs, not-found results).
- Use deterministic mock data; avoid dependencies on network connectivity or machine-specific file paths.

### 7. Documentation & Learning Resources
- Every phase must include or update its designated learning guide in `docs/learning/`.
- Provide architectural flow diagrams (e.g., `NavLink` -> `Router` -> `RouteView` -> `MainLayout` -> `@Body` -> `Page`).
- Document key design decisions, trade-offs, and verification commands.

### 8. Dependency Management
- When a task requires downloading/installing NuGet packages or other external dependencies, stop before installing and ask the user to do it manually; explain why the dependency is required and wait before continuing.
