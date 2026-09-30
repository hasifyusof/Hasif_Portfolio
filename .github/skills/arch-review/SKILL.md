---
name: arch-review
description: Use this skill to review any staged code before committing to ensure Clean Architecture was not violated.
---

Conduct a Principal Architecture Review on the following code/diff:
[Paste code or diff here]

Evaluate strictly against:
1. Clean Architecture Boundaries: Does UI or Api violate Inversion of Control? Are core entities free of UI/database concerns?
2. Blazor Server Performance: Are there unnecessary re-renders, unhandled async tasks, or missed CancellationToken allocations?
3. Security & Safety: Is user-provided Markdown or input sanitized? Are forms protected by DataAnnotations validation?
4. Resilience: Are error boundaries or fallback UI states properly configured?

Output:
- PASS / FAIL verdict
- Architectural findings (Critical, Major, Minor)
- Concrete remediation suggestions with code snippets.
