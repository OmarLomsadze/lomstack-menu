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

## 22 December 2026 · 0 founder hours (redesign session with Claude Code)

- Changed: new design for the editor and the public menu page. Added a live preview before publishing, a QR code on the finished screen, a jump to the next marked line, and Delete everything on every edit screen, with a confirmation; before, only published menus could be deleted there.
- Decided: the editor no longer imports the shared LomStack tokens and is light only, because white and yellow carry meaning. The synced token file stays in the repo unused.
- Measured: all budgets held (axe 0 on 7 pages, editor LCP 1.45–2.36 s, public page 0.23–0.48 s with other work running on the machine, and still about 4 KB). Fixed on the way: Georgian and English pages wider than a phone screen, and a skip link that left the page.

## 22 December 2026 · 0 founder hours (dropdowns, session with Claude Code)

- Shipped: one dropdown component, `web/src/app/shared/select.ts`, in place of the browser's own select boxes. It works with a mouse, a finger, the arrow keys, typing and a screen reader, and stays inside the screen or the dialog it opens in.
- Measured: all page budgets held.

## 29 December 2026 · 0 founder hours (wording, session with Claude Code)

- Changed: the site no longer says that AI reads the menu, because production has no Workers AI key and uses the offline parser. The translate button shows only when the server has a model. The privacy page now says that the text stays on our server.
- To do when a key is added: the button comes back by itself, but "How it works" and the privacy page must name the AI provider again.
- Fixed: the offline parser took a description that starts with a capital letter for a section title, also on the public sample. It now keeps it with the dish, in English, Georgian and Russian. The live sample was read again.
- Measured: 48 of 48 tests passed, and the 20-menu test set stayed at 97/108.
