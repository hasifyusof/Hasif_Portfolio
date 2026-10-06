# Safe Markdown rendering in a Blazor application

Markdown makes long-form content easier to write, but rendered Markdown is HTML. HTML must be treated as untrusted before it is inserted into a page.

## Keep processing behind an abstraction

The blog service loads Markdown and metadata, converts the content to HTML, and sanitizes the result. The Blazor component receives only the sanitized HTML and does not need to know which parser or sanitizer is used.

## Sanitize before rendering

Blazor encodes ordinary strings as text. Rendering with `MarkupString` bypasses that encoding, so only HTML that has passed through the sanitizer should be used that way. Disabling raw HTML in the Markdown pipeline is an additional safeguard, not a substitute for sanitization.
