# UAS requirements: University Website (WEB)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** WEB  
**Release:** 4 Admission and website  
**Business rules used most:** BR-27, BR-28 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.8 University Website (WEB)

The website is the public face of the university and the entry point to the secure portals.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-WEB-01 | The system shall provide one central website, open without sign-in: home page, about the university, the four departments and their programs, admission information, academic calendar, notices and contact details. | M |
| FR-WEB-02 | Each department shall have a page that only its Chairman and Coordinator can edit, after approval (FR-WEB-07). | M |
| FR-WEB-03 | The website shall show notices marked public, including examination routines, special-examination dates and admission notices. | M |
| FR-WEB-04 | The website shall show the current admission circular, deadlines and apply link, taken automatically from the Admission module and kept in step with it. | M |
| FR-WEB-05 | A visitor shall search an admission result with applicant ID and date of birth, and see only that applicant’s result and allocation. The search is rate limited (NFR-SEC-05). | M |
| FR-WEB-06 | The website shall link to the applicant, student, faculty and staff sign-in pages. | M |
| FR-WEB-07 | Authorised editors shall create, edit and publish pages and notices. A page becomes public only after an approver other than its author approves it. Every change is kept as a version and audited. | M |
| FR-WEB-08 | The website shall show a faculty directory with name, department, designation, qualifications, specialisation and official email, taken from FR-FAC-01. | S |
| FR-WEB-09 | A verification page shall take a document number or QR code and show document type, number, student name, ID, program, CGPA or degree, issue date, and whether the document is valid or revoked. It shows no other personal data and is rate limited. | M |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-01 | Visitor | Read university, department, program and admission information and public notices | WEB |
| UR-02 | Visitor | Search an admission result with applicant ID and date of birth, and verify a transcript or certificate by its number or QR code | WEB |
| UR-21 | Department Coordinator | Maintain the department’s page on the website | WEB |
| UR-38 | Website Editor | Create, edit and publish pages and notices after approval | WEB |
