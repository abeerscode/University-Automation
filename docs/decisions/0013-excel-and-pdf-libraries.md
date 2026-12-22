# ADR-0013: ClosedXML for Excel

- Status: Accepted for Excel (product owner, questions.md Q-16, 2026-12-22). The PDF part is replaced by ADR-0016.
- Date: 2026-12-20, revised 2026-12-22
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

The product owner's answer to Q-16: approve ClosedXML. For PDF, prefer a library that runs locally and permits development
and commercial deployment without fees, subscriptions, registration or calls to an outside service; QuestPDF only if its
conditions can be met, otherwise propose another library before using it. No paid licence without approval.

## Decision

- ClosedXML 0.105.1 for Excel. SixLabors.Fonts is pinned at 1.0.0 (Apache-2.0) in `Directory.Packages.props`.
- ClosedXML is used only in UA.Integration, behind the Facade port `IExportFileWriter`, which turns a list into an Excel
  or CSV file (and later behind a reader port for imports), so that it can be replaced without a change of the business layer.
- CSV needs no library.
- QuestPDF is not used: its free licence depends on what the university is and who runs the system, which fails the
  product owner's condition of free commercial deployment. The PDF library is proposed in ADR-0016.

## Consequences

- Excel export (FR-SEC-12) and Excel import (FR-SEC-14, FR-ADM-10, FR-EXM-12) can be built.
- An update of ClosedXML or SixLabors.Fonts needs a look at its licence first, because licences in this table have
  changed between versions.
