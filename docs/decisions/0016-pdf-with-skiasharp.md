# ADR-0016: SkiaSharp with HarfBuzz for PDF

- Status: Accepted (product owner, questions.md Q-27)
- Date: 2026-12-22
- Requirement IDs: SR-17, FR-SEC-12, FR-ADM-08, FR-EXM-05, FR-FIN-07, FR-EXM-25, FR-STU-18

## Context

The product owner's answer to Q-16 asks for a PDF library that runs locally and permits development and commercial
deployment without fees, subscriptions, registration or outside services (ADR-0013). Names are entered in Bangla, so the
library must shape Bengali script: join conjuncts and place vowel signs before or after the consonant.

Checked on nuget.org on 2026-12-22:

| Package | Version | Licence | Remarks |
|---|---|---|---|
| SkiaSharp | 4.159.0 | MIT | 2D graphics of Google Skia; writes PDF with `SKDocument.CreatePdf`. QuestPDF is itself built on it |
| SkiaSharp.HarfBuzz | 4.159.0 | MIT | Shapes text with HarfBuzz before Skia draws it, so Bengali conjuncts come out right |
| HarfBuzzSharp | 15.0.0.100 | MIT | Pulled in by SkiaSharp.HarfBuzz |
| SkiaSharp.NativeAssets.Linux.NoDependencies | 4.159.0 | MIT | Only for a Linux server; Windows and macOS assets come with SkiaSharp |
| QuestPDF | 2026.9.2 | Community licence or paid | Free only for some organisations (ADR-0013): rejected |
| PDFsharp-MigraDoc | 6.2.4 | MIT (6.5.1 is AGPL-3.0) | No Bengali shaping found: rejected |

## Decision

- PDF documents are drawn with SkiaSharp 4.159.0 and shaped with SkiaSharp.HarfBuzz 4.159.0, only in UA.Integration
  (`Reporting/`). A PDF export of a list (FR-SEC-12) goes through the same port as Excel and CSV, `IExportFileWriter`;
  an official document (admit card, receipt, transcript) goes through the Facade port `IPdfRenderer`.
- Skia has no page layout. UA.Integration gets a small layout helper of its own: text blocks with line breaks, tables that
  continue on the next page, images (photo, signature, QR code), page header, footer and page numbers. The Facade describes a
  document as a plain model (title, blocks, tables); it never sees Skia.
- The fonts Noto Sans and Noto Sans Bengali (SIL Open Font License 1.1) are delivered with the site, so the server needs no
  installed font.
- The first work is a test page with Bangla names that a person looks at. If the letters are wrong, this decision is opened
  again before any document is built on it.

## Consequences

- No licence fee, whoever runs the system; the packages need no account and call no outside service.
- More code of our own than with QuestPDF: the layout helper must be written and tested (page breaks, long tables).
- A Linux server needs the NoDependencies native package; it is added when the hosting is chosen (Q-17).
- The port keeps the choice replaceable: another library would change only UA.Integration.
