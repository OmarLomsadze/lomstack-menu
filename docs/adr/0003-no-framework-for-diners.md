# 3. No framework on the page that matters most

Status: accepted, 22 December 2026

## Decision

- The owner's editor is an Angular 22 app. The diner's menu page is plain HTML rendered by the .NET API: no JavaScript at all, system fonts, one inline stylesheet allowed by its SHA-256 hash in the Content-Security-Policy, cached for five minutes.
- The accent colour is darkened or lightened until it reaches 4.5:1 against the theme, so an owner can't pick an unreadable colour.

## Consequences

Measured on 22 December 2026 on a development machine: the public page is about 4 KB in one request, LCP 0.22 s under throttled phone conditions, against 1.3–2.2 s for the Angular pages.
