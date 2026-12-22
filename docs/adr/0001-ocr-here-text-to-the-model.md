# 1. OCR on our own server, only text to the model

Status: accepted, 22 December 2026

## Context

Menus arrive as PDFs and phone photos. Sending files to an AI service would send whatever is in them: faces, receipts, handwriting. The free AI tiers differ in what they do with content: Google's Gemini free tier says content may be used to improve products and read by human reviewers, and allows only paid services for users in the EEA, Switzerland and the UK.

## Decision

- The worker reads the PDF's text layer with PdfPig. Pages with fewer than 40 letters or digits are rendered with PDFium and read with Tesseract (`eng+kat+rus`) in the same container. Photos are decoded and re-encoded first, which drops metadata and rejects malformed images.
- Only the extracted text, capped at 12,000 characters, goes to the model: Llama 3.3 70B on Cloudflare Workers AI, whose data-usage page states that customer content is not used to train models.
- The model sits behind `IMenuModel`. Without credentials an offline parser runs, so the project works from a clean clone and the comparison stays honest.
- Uploaded files and page images are deleted after 7 days.

## Consequences

- Georgian OCR quality decides Georgian accuracy; the 20-menu test set measures it separately by language.
- The free allowance is 10,000 neurons a day and stops with an error when used up; Menu counts usage and shows "back tomorrow" before that.
