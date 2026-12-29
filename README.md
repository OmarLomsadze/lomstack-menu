LomStack's own product.

# LomStack Menu

Upload a PDF or a photo of a menu. Get a fast, accessible menu page and a QR code. It reads the menu, and the owner checks every line before it goes live. Free beta at [lomstack.com/menu](https://lomstack.com/menu).

![The sample review screen beside the original PDF, then the published menu page](docs/media/menu-20s.gif)

Recorded headless at phone size on 22 December 2026 with the local stack; re-record against production with captions for the case-study page.

## Run it locally

```sh
docker compose up --build
```

Open <http://localhost:8082/menu>. A sample menu is read at start-up and published at <http://localhost:8082/menu/m/sample-cafe>. Without Cloudflare credentials the worker uses the offline parser, so everything works with no account and no internet. To use the AI model, set `CF_ACCOUNT_ID` and `CF_API_TOKEN` (a token with Workers AI Read and Edit) before `docker compose up`.

- Unit tests: `dotnet test tests/Menu.Tests`
- Test set (20 menus): `docker compose run --rm --no-deps worker score /testset`. Regenerate the menus with `dotnet run --project tests/TestSet -- tests/TestSet/menus`.

## How it works

```
Angular editor ──► Menu.Api (.NET 10) ── INSERT job, NOTIFY ──► PostgreSQL 19 ◄── Menu.Worker (.NET 10, 1 GB cap)
     ▲                 │  /m/{slug}: plain HTML, no JS                             │  takes the server-wide heavy lock
     └── SignalR ◄─────┘  /m/{slug}/qr.svg                                         ├─ PdfPig text layer
                                                                                    ├─ PDFium page images
                                                                                    ├─ Tesseract OCR (eng, kat, rus)
                                                                                    ├─ IMenuModel: Workers AI or offline parser
                                                                                    └─ SourceCheck: prices and names against the original
```

## Design

Kitchens write orders on carbon pads: the white sheet is the original, the yellow one is the copy. The editor works the same way. White is always the venue's own file and yellow is always what we read from it, side by side while the owner checks. Prices that need a look are circled in red. On a phone the original stays pinned above the lines.

The diner's page belongs to the venue, not to us. It has three looks (Paper, Slate, Garden) that differ in layout and type as well as colour, all from system fonts, with no script and nothing to download. The editor uses Instrument Sans and Noto Sans Georgian, self-hosted, both condensed for headings so long Georgian words fit a phone.

## Decisions

- [ADR 1: OCR on our own server, only text to the model](docs/adr/0001-ocr-here-text-to-the-model.md)
- [ADR 2: The model proposes, the owner approves](docs/adr/0002-model-proposes-owner-approves.md)
- [ADR 3: No framework on the page that matters most](docs/adr/0003-no-framework-for-diners.md)

## Measured numbers

Taken on 22 December 2026 on a development machine with the stack in Docker.

| What | Result | How |
|---|---|---|
| Test set, offline parser | 97 of 108 items right (name and price), 89.8%: English 96.1%, Georgian 83.8%, Russian 85.0%. 14 of 20 menus needed no edits | `worker score`, 20 self-made menus: 7 text PDFs, 7 scans, 6 photos |
| Test set, Workers AI | not measured yet: needs the founder's Cloudflare token | same command with `CF_*` set |
| Hidden instructions | 2 of 2 had no effect (offline parser; the AI run is the test that matters) | same run |
| Public menu page | about 4 KB, 1 request, LCP 0.23–0.48 s, 0 axe violations | `tests/Budgets`, throttled phone profile |
| Editor pages | LCP 1.45–2.36 s, CLS 0.000, 0 axe violations on 5 pages | `tests/Budgets` |
| Time to review screen | 0.4–0.7 s for one page, 3.2 s for five photos with OCR | worker log |
| Worker memory | 189 MiB peak while OCR-ing five photos | `docker stats` |
| Tests | 35 | xUnit |

The first budget run missed: the brand link's accessible name didn't include its visible "Beta" label, and the How it works facts shifted the layout by 0.27. Both fixed.

## Security and abuse

- Uploads: 10 MB per file, one PDF up to 8 pages or five photos, type checked by content, 3 uploads per IP per hour, a daily cap shared with the AI allowance.
- Edit access by a 192-bit token in the URL fragment, so it never reaches server logs; only its SHA-256 hash is stored.
- Public pages: text only, no links from menus, `noindex`, a report form, and an admin takedown endpoint (`X-Admin-Token`).
- Files deleted after 7 days; unpublished menus after 30.

## Not done

- Accuracy and cost with the real model; the "menus published by real users" count starts at launch.
- Accounts, several menus per owner, dish photos, a sold-out switch, custom domains, nightly off-server backup (needs a destination).
- The Georgian interface text was written by Claude and needs a native speaker's review.

## Licence

AGPL-3.0 for the code (see LICENSE). Fonts: Instrument Sans and Noto Sans Georgian, both under the SIL Open Font License 1.1, installed from the `@fontsource-variable` packages. The LomStack and LomStack Menu names, logo and design are not covered.

Built by LomStack, a design and software studio in Tbilisi.
