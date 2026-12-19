# ADR-0009: Libraries still to choose (PDF, Excel, password hashing, payment gateway)

- Status: Proposed
- Date: 2026-12-19
- Requirement IDs: SR-17, SR-18, SR-19, NFR-SEC-02

## Context

Some requirements need third-party libraries or services whose licence or cost the product owner must accept.

## Decision needed from the product owner

| Need | Requirement | Candidates for Claude to propose | Notes |
|---|---|---|---|
| PDF documents (admit cards, receipts, transcripts) | SR-17 | QuestPDF, PdfSharp/MigraDoc | Check the licence terms for a university before accepting |
| Excel import and export | SR-17, SR-18 | ClosedXML, MiniExcel | |
| Password hashing | NFR-SEC-02 (bcrypt or Argon2) | BCrypt.Net-Next, Konscious.Security.Cryptography.Argon2 | Decided in ADR-0010: BCrypt.Net-Next |
| Payment gateway | SR-19 | The bank or mobile financial service the university contracts | Needs merchant credentials and a sandbox |

## Rule for Claude

When a task first needs one of these, write a new ADR as `Proposed` with the chosen package, its licence and
version, add the question to `docs/questions.md`, and build behind the Facade port with a fake adapter until
the ADR is `Accepted`.
