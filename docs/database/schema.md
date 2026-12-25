# UAS database design: conventions and index

SQL Server 2022, one database (`UniversityAutomationDb`), EF Core 10 code-first. Every table is designed in
`schema/<module>.md`, approved in `approvals.md`, and only then created by a migration (ADR-0002).

## Index

| Module                    | Design file                            | Schema keys      |
| ------------------------- | -------------------------------------- | ---------------- |
| Administration & Security | `schema/07-administration-security.md` | SEC1, SEC1a to SEC1c |
| Academic Management       | `schema/03-academic-management.md`     | ACA1, ACA2, ACA3 |
| Faculty & Staff           | `schema/06-faculty-staff.md`           | FAC1, FAC2       |
| Student Management        | `schema/02-student-management.md`      | STU1, STU2       |
| Fees & Finance            | `schema/05-fees-finance.md`            | FIN1             |
| Examination & Results     | `schema/04-examination-results.md`     | EXM1             |
| Admission                 | `schema/01-admission.md`               | ADM1             |
| University Website        | `schema/08-university-website.md`      | WEB1             |

The requirement-level list of entities and fields is in `entities.md`.

## Naming

- Database schemas group tables by module: `adm`, `stu`, `aca`, `exm`, `fin`, `fac`, `sec`, `web`.
- Tables: singular PascalCase (`aca.Offering`). Columns: PascalCase (`SemesterNo`).
- Primary key `Id` (`int` identity), except where a requirement fixes the key: `stu.Student` uses its
  `StudentId` `char(8)` (BR-04) as the primary key.
- Foreign keys `<Referenced>Id`; constraint names `FK_<Table>_<Referenced>`; indexes `IX_<Table>_<Columns>`;
  unique indexes `UX_<Table>_<Columns>`.
- Enumerations are stored as `nvarchar(30)` with a check constraint listing the allowed values.

## Column types

| Kind                   | Type                                                    |
| ---------------------- | ------------------------------------------------------- |
| Text                   | `nvarchar(n)`; longer text `nvarchar(max)`              |
| Money (Taka)           | `decimal(18,2)`                                         |
| Marks                  | `decimal(5,2)`                                          |
| GPA, CGPA, grade point | `decimal(3,2)`                                          |
| Percentages            | `decimal(5,2)`                                          |
| Credits                | `decimal(4,1)`                                          |
| Dates                  | `date`; timestamps `datetimeoffset(0)`                  |
| Flags                  | `bit`                                                   |
| Concurrency            | `rowversion` named `RowVersion` on every aggregate root |

## Required on every table

- `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` (set by the audit interceptor).
- A foreign key for every reference; no orphan IDs (NFR-DAT-01).
- An index for every foreign key and every column a list screen filters on.
- `ON DELETE NO ACTION` everywhere. Protected history (BR-42) is never deleted.

## Normalization

- Design to third normal form (3NF) by default: every non-key column depends on the key, the whole key,
  and nothing but the key.
- No repeating groups or comma-separated lists in a column; use a child table.
- No derived values stored (totals, GPA, balances), except where a requirement says the value must be kept
  as it was at a point in time (published results, issued documents, ledger balances). Each such exception
  is marked "Denormalized: <reason and requirement ID>" in the design.
- Reference data (departments, fee types, statuses with attributes) lives in its own table, not in free text.

## Patterns

- **Versioned records** (results, configuration parameters, curricula, scales, web pages): `VersionNo`,
  `SupersedesId` (self-FK), and a filtered unique index on the current version.
- **Approval references** (BR-41): a nullable `ApprovalRecordId` FK to `sec.ApprovalRecord` on every table
  whose rows record a paper decision.
- **Ledger** (FIN): append-only; a correction is a reversing row with `ReversesId`.
- **Status history**: a `<Thing>StatusHistory` table with old status, new status, effective date, reason,
  user and approval reference.

## How a design file is written

Use `schema/TEMPLATE.md`. Each table lists: purpose and requirement IDs; columns (name, type, null, key,
references, notes); indexes and unique keys; check constraints; seed data. End with an ER summary (Mermaid)
and a list of open points.
