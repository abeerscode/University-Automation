# ADR-0013: ClosedXML for Excel and QuestPDF for PDF

- Status: Proposed
- Date: 2026-12-20
- Requirement IDs: SR-17, SR-18, FR-SEC-12, FR-SEC-14

## Context

Exports (FR-SEC-12), imports (FR-SEC-14, SR-18) and the documents of SR-17, such as admit cards, receipts and
transcripts, need an Excel and a PDF library. ADR-0009 left both open, because the product owner must accept their
licences. Names are in Bangla, so the PDF library must join and reorder the letters correctly (text shaping).

Licences as published on nuget.org and questpdf.com on 2026-12-20:

| Package | Version | Licence | Remarks |
|---|---|---|---|
| ClosedXML (Excel) | 0.105.1 | MIT | Reads and writes .xlsx. It uses SixLabors.Fonts: 1.0.0 is Apache-2.0, but 2.x has its own licence |
| QuestPDF (PDF) | 2026.9.2 | QuestPDF Community License 3.0, or a paid one | Free for "an academic institution, whether public or private, that is publicly funded or operated on a non-profit basis", also for its own educational administration. Other public-sector bodies must pay |
| PDFsharp-MigraDoc (PDF) | 6.2.4 | MIT | Version 6.5.1 is AGPL-3.0, so updates would stop at an older version. No sign of shaping for Bangla was found |

## Decision

- ClosedXML 0.105.1 for Excel. SixLabors.Fonts stays at 1.x.
- QuestPDF 2026.9.2 for PDF, with the Community licence, if the product owner confirms that the university is an
  academic institution in the sense of that licence.
- Both are used only in UA.Integration, behind Facade ports (`IExcelExporter`, `IPdfRenderer`), so that either can be
  replaced without a change of the business layer.
- CSV needs no library.
- The first work with QuestPDF is a test page with Bangla names that a person looks at. If the letters are wrong, this
  decision is opened again before any document is built on it.

## Consequences

- The licence of QuestPDF depends on what the university is. If it is run by or sold to an organisation that is not an
  academic institution, a paid licence is needed.
- An update of either package needs a look at its licence first, because licences in this table have changed between versions.
- A Bangla font with a free licence, for example Noto Sans Bengali, is delivered with the site.
