# UAS requirements: Admission (ADM)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** ADM  
**Release:** 4 Admission and website  
**Business rules used most:** BR-03, BR-04, BR-27, BR-28, BR-37, BR-39, BR-41 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.1 Admission (ADM)

Admission takes an applicant from the circular to a student record. The admission test itself is held on paper outside the system.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-ADM-01 | The system shall let the Admission Committee create a circular per intake: admission units and their departments; seats per department; quota categories and seats, if any; eligibility rules per department (BR-27); application window; test date and venue per unit; result date; choice window; allocation round dates; admission fee deadline; document verification dates; and admission closure date. Publishing the circular shows it on the website (FR-WEB-04). | M |
| FR-ADM-02 | The system shall let applicants register and sign in with a verified mobile number or email (NFR-INT-10). | M |
| FR-ADM-03 | The system shall provide an online application with the fields of Section 11.2, photo and signature. Certificate uploads are optional. Each application targets one admission unit. | M |
| FR-ADM-04 | On submission, the system shall check the BR-27 rules of every department in the unit and show each failed rule by name. An applicant who meets no department’s rules cannot pay. | M |
| FR-ADM-05 | For O/A Level and foreign results, the applicant shall enter subjects and grades and upload grade sheets. The system converts grades by the configured table, and the Admission Committee approves the equivalence before payment is allowed. | M |
| FR-ADM-06 | The system shall block a second application of the same person (same SSC and HSC roll, board and year) to the same unit in one intake. | M |
| FR-ADM-07 | The system shall mark an application complete only after the application fee is paid, and issue a receipt. Payment does not guarantee a seat. | M |
| FR-ADM-08 | The system shall generate an admit card (PDF) for each complete application, with applicant ID, test roll, photo, signature, unit, test date and venue. | M |
| FR-ADM-09 | The system shall show the applicant the status of each application: submitted, paid, admit card ready, result published, selected, allocated, admission confirmed, admitted, cancelled. | M |
| FR-ADM-10 | The system shall import test marks (applicant ID, marks, present or absent) from Excel/CSV, with validation and an error report. | M |
| FR-ADM-11 | The system shall produce the merit list of each unit by test marks with the BR-28 tie rules, list every tie it broke, and publish the result for search on the website (FR-WEB-05). | M |
| FR-ADM-12 | In the choice window, each selected applicant shall rank the departments of the unit they are eligible for. | M |
| FR-ADM-13 | The system shall allocate seats round by round, by merit and choice, filling quota seats from their categories first. Each round is published. An admitted applicant moves to a higher choice when a seat frees, unless they have stopped migration. | M |
| FR-ADM-14 | An allocated applicant shall pay the admission fee by the deadline and present original documents. The committee marks the documents verified and confirms admission. An allocated applicant who does not pay by the deadline loses the seat, which passes to the next round. | M |
| FR-ADM-15 | When an applicant confirms admission in one unit, the system shall cancel that applicant’s selections and allocations in other units of the intake. | M |
| FR-ADM-16 | On the admission closure date, the system shall run SR-06 for each department: rolls in merit order of the admitted applicants, IDs (BR-04), sections by roll range (BR-03), registrations, first dues, and the move of applicant payments. No allocation is possible after closure; vacant seats are reported. | M |
| FR-ADM-17 | A payment with no final status shall be checked against the gateway (NFR-INT-03). A payment confirmed after the seat has been released is listed for the Accountant, who refunds it (FR-FIN-12). | M |
| FR-ADM-18 | An admitted applicant may cancel admission before closure. The seat is released to the next round. A fee is refunded only where the circular allows it. | S |
| FR-ADM-19 | The system shall send the admission notifications of Section 12. | S |
| FR-ADM-20 | The system shall provide the admission reports of Section 12, with Excel and PDF export. | M |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-03 | Applicant | Register with a verified mobile number or email, check eligibility, and apply to one or more admission units | ADM |
| UR-04 | Applicant | Pay the application fee online, get a receipt, and download the admit card | ADM, FIN |
| UR-05 | Applicant | See the test result and merit position, rank department choices, follow allocation rounds and stop migration | ADM |
| UR-06 | Applicant | Pay the admission fee, submit documents for verification, and see the admission confirmed | ADM, FIN |
| UR-33 | Admission Committee | Publish circulars with units, seats, eligibility rules and dates | ADM |
| UR-34 | Admission Committee | Approve equivalences, import test marks, publish merit lists, run allocation rounds and close admission | ADM |
