# Designing for resilience

Reliable systems are designed around the possibility that a dependency will be slow, unavailable, or return an unexpected result. Resilience starts with making those failure modes explicit.

## Make failure boundaries clear

Keep external calls behind focused abstractions. Callers can then handle timeouts and unavailable services without spreading transport details across the application.

## Prefer bounded work

Use cancellation tokens and sensible time limits for asynchronous operations. Bounded work helps prevent a slow dependency from consuming resources indefinitely.

## Return useful outcomes

Distinguish an empty result from a failed operation. Clear outcomes let the presentation layer communicate accurately and help operators diagnose issues.
