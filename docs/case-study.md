_Text for lomstack.com/work/menu, added to the website by the founder. Numbers in [n] are measured on the production server at launch; the others were taken on 22 December 2026 on a development machine and must be re-measured._

OUR OWN PRODUCT

# LomStack Menu

Upload a PDF or a photo of a menu. Get a fast, accessible menu page and a QR code. AI reads the menu; the owner checks every line before it goes live.

**Open the live demo:** https://lomstack.com/menu · **Read the code:** https://github.com/OmarLomsadze/lomstack-menu

| | |
|---|---|
| Type | Our own product. Designed and built by LomStack. Not a client project. Free beta. |
| Dates | 22 February – 14 March 2027 |
| Hours | [n] |
| Stack | Angular 22, .NET 10, PostgreSQL 19, PdfPig, PDFium, Tesseract, Cloudflare Workers AI |
| Status | Live beta with a daily limit |
| Last measured | [date] |

## Try this in two minutes

1. Open the sample menu on your phone.
2. Open the sample's review screen and see what the reader got wrong.
3. Upload your own PDF.

## The brief

**Who it's for:** cafés and restaurants whose QR code opens a PDF nobody can read on a phone. **The one job:** turn that PDF into a menu page that opens at once and works with a screen reader. **The main constraint:** an AI reads strangers' files, so it must not invent prices, must not guess allergens, and must not send more than it needs.

## Three decisions

**OCR on our own server, only text to the model.** We read the PDF's text layer, or run open-source OCR that supports Georgian, on our own server. Only the text goes to the AI model, never the file. We ruled out one well-known free tier because its own terms allow human review of free-tier content and forbid it for EU users. The model sits behind one interface, so it can be changed without touching the rest.

**The model proposes, the owner approves.** The AI's answer must fit a fixed format. Every price is checked against the numbers in the original, and lines that look like instructions are flagged rather than published. The AI never fills in allergens; only the owner can. Nothing goes live until the owner ticks that they checked every line. In our test set, [n] of [n] menus with hidden instructions had no effect.

**No framework on the page that matters most.** The owner's editor is Angular. The diner's page is plain HTML with no JavaScript, about 4 KB in one request, with colours adjusted until they pass contrast.

## Measured numbers

| Value | Result | Tool | Conditions |
|---|---|---|---|
| Menu page | [n] KB, [n] request(s), opens in [n] s | DevTools, throttled | the same café's PDF takes [n] s |
| Accuracy, 20-menu test set | [n]% of items with the right name and price (English [n]%, Georgian [n]%, Russian [n]%); [n] of 20 needed no edits | scoring script | Workers AI, Llama 3.3 70B |
| Hidden instructions | [n] of [n] had no effect | scoring script | |
| Upload to review screen, median | [n] s | our database | |
| Cost per menu at list price | [n] neurons | our database | |
| Menus published by real users | [n] | our database | [date] |
| axe violations | 0 | axe-core in CI | |

## Accessibility and privacy notes

The menu page uses real headings, lists and a section menu, works at 200% zoom, and has no motion. Manual pass: [results]. Files are deleted after 7 days. Cut for launch: accounts, dish photos, custom domains.

## For your project

If you want AI in your product without surprises, start with our AI audit. [Book one](https://lomstack.com).
