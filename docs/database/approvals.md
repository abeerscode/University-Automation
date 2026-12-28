# Schema approvals

Only the product owner edits this file. Claude reads it and must not change it (a hook blocks edits).

To approve: review the design file, then change the key's status to `Approved` and fill in the date.
To request changes: set `Changes requested` and write what to change in the Notes column.

A migration named `<KEY>_<Name>` can only be created when `<KEY>` is `Approved` here.

| Key   | Status   | Date       | Design file                          | Notes |
| ----- | -------- | ---------- | ------------------------------------ | ----- |
| SEC1  | Approved | 2026-12-19 | schema/07-administration-security.md |       |
| SEC1a | Approved | 2026-12-21 | schema/07-administration-security.md |       |
| SEC1b |          |            |                                      |       |
| SEC1c | Approved | 2026-12-27 | schema/07-administration-security.md |       |
| ACA1  | Approved | 2026-12-21 | schema/03-academic-management.md     |       |
| FAC1  | Approved | 2026-12-21 | schema/06-faculty-staff.md           |       |
| STU1  | Approved | 2026-12-28 | schema/02-student-management.md      |       |
| ACA2  | Pending  |            | schema/03-academic-management.md     |       |
| FAC2  | Pending  |            | schema/06-faculty-staff.md           |       |
| FIN1  | Pending  |            | schema/05-fees-finance.md            |       |
| EXM1  | Pending  |            | schema/04-examination-results.md     |       |
| STU2  | Pending  |            | schema/02-student-management.md      |       |
| ACA3  | Pending  |            | schema/03-academic-management.md     |       |
| ADM1  | Pending  |            | schema/01-admission.md               |       |
| WEB1  | Pending  |            | schema/08-university-website.md      |       |

<!-- For a later change to an approved design, add a new key such as ACA1a with status Pending. -->
