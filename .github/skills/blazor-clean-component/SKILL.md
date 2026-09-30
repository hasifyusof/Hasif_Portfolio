---
name: blazor-clean-component
description: Use this skill whenever you need Copilot to scaffold or refactor a Blazor Server component according to Clean Architecture standards.
---

Create a Blazor component named [ComponentName] for the [FeatureName] feature.

Requirements:
- Target: .NET 10 Blazor Server
- Use file-scoped namespaces or standard razor conventions.
- Explicitly annotate component parameters with [Parameter].
- Use EventCallback or EventCallback<T> for child-to-parent communications.
- Prevent memory leaks: implement IDisposable or IAsyncDisposable if subscribing to events or JS runtimes.
- Avoid raw DOM manipulation; use ElementReference where necessary.
- Include CSS isolation (.razor.css) tokens if custom styling is needed.
- Write brief inline comments only to clarify non-obvious data flows.