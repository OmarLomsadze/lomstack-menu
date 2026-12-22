# 2. The model proposes, the owner approves

Status: accepted, 22 December 2026

## Decision

- The model must answer in a fixed JSON schema (Workers AI JSON mode). A malformed answer is retried once, then the job fails visibly.
- `SourceCheck` validates every answer against the text we read: prices must appear among the numbers in the original, names must mostly appear in it, and text that looks like an instruction or a link is flagged. Markup and control characters are removed, lengths capped.
- The prompt tells the model the menu is data. That is a request, not a guarantee, so the checks above don't rely on it. Test menus with hidden instructions are part of the test set.
- Allergens and dietary labels are never taken from the model. Owners pick them from a fixed list.
- Nothing is published until the owner ticks that they checked every line. Lines still flagged are counted on the publish form.
- Translations are stored as "machine" and labelled on the public page until the owner marks them checked.

## Consequences

The worst a bad model answer can do is produce a draft with red marks on it. A wrong allergen can't come from the AI at all.
