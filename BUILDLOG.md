# Build log

One entry per session: date, hours, three lines.

## 21–22 December 2026 · 0 founder hours (prep session with Claude Code, ahead of weeks 8–10)

- Shipped: reading pipeline (PdfPig, PDFium, Tesseract with Georgian, Workers AI adapter, offline parser), source checks, review editor in English and Georgian, publish with theme and contrast-corrected accent, plain-HTML menu page, QR code, reports and takedown, 20-menu test set with a scorer.
- Decided: Llama 3.3 70B on Workers AI after checking Cloudflare's pages (10,000 free neurons a day, hard stop, no training on content); only text leaves the server.
- Measured: offline parser 97/108 items right (Georgian 83.8%); public page LCP 0.22 s. First budget run missed an accessible-name mismatch and a 0.27 layout shift; both fixed.

## 22 December 2026 · 0 founder hours (session with Claude Code)

- Changed: the app now runs under `lomstack.com/menu` instead of its own subdomain, locally and in production.
- Decided: paths over subdomains, by the founder's choice. The four apps share one browser origin, which the platform README explains.
- Measured: A 0.27 layout shift on the sample review page, from the page image arriving late. Fixed; all budgets held.
