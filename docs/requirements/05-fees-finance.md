# UAS requirements: Fees and Finance (FIN)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** FIN  
**Release:** 2 Academics and fees  
**Business rules used most:** BR-37, BR-38, BR-39, BR-40, BR-42 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.5 Fees and Finance (FIN)

This module collects student and applicant fees and keeps a ledger that cannot be edited. University accounting (budgets, expenses, salaries) is outside its scope.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-FIN-01 | The Accountant shall configure the fee types of BR-37 per department, with amount, unit (per semester, per course, per application, per request) and the term from which it applies, citing the Syndicate approval. | M |
| FR-FIN-02 | A student pays the rates of the batch they currently belong to; a readmitted student pays the new batch’s rates. | M |
| FR-FIN-03 | The system shall create dues automatically: at application, at admission, at semester registration, on the exam entry form, on non-collegiate standing, at readmission, at re-scrutiny or document requests, and for a late action. | M |
| FR-FIN-04 | A student who is not Active shall get no new semester dues. Cancelling a registration (readmission, withdrawal) cancels its unpaid dues. | M |
| FR-FIN-05 | The system shall accept online payment through the gateway, with the states pending, successful, failed and unconfirmed. A repeated callback never records a payment twice (NFR-INT-02). | M |
| FR-FIN-06 | The Accountant shall record each deposit at the university’s bank booth with the bank slip number. Offices take no cash (BR-39). | M |
| FR-FIN-07 | Every payment shall get a numbered receipt (PDF). | M |
| FR-FIN-08 | Each due shall be paid in full; one payment may cover several dues. An online amount that differs from the dues chosen is held as a mismatch (NFR-INT-05). | M |
| FR-FIN-09 | The system shall keep a ledger for each student and applicant: dues, payments, waivers, reversals, refunds and balance, with history. Applicant payments move to the student ledger at admission closure. | M |
| FR-FIN-10 | A due becomes overdue the day after its due date. Overdue dues block registration confirmation (FR-ACA-08) and the admit card (FR-EXM-05). No unpaid due at all is required for the accounts clearance (FR-STU-19). | M |
| FR-FIN-11 | Payments and ledger entries shall never be edited. A correction is a reversing entry with a reason. | M |
| FR-FIN-12 | When money must be returned, the Accountant shall record a reversing entry and a refund with amount, method, account reference and approval reference. The refund is paid outside the system, and its status moves from Refund pending to Refunded when the transfer reference is recorded. | M |
| FR-FIN-13 | The system shall provide a gateway reconciliation report comparing gateway settlements with recorded payments, including mismatches and unconfirmed payments. | M |
| FR-FIN-14 | The system shall apply the late fine once per late action, from the calendar dates (BR-39). | M |
| FR-FIN-15 | The system shall record a full or half free-studentship as a reduction of a student’s semester fee for one semester, with the approval reference (BR-40). | S |
| FR-FIN-16 | The system shall provide the finance reports of Section 12. | M |
| FR-FIN-17 | The payment gateway’s service charge, if any, is paid by the payer. It is shown before payment and is not part of any due. | M |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-04 | Applicant | Pay the application fee online, get a receipt, and download the admit card | ADM, FIN |
| UR-06 | Applicant | Pay the admission fee, submit documents for verification, and see the admission confirmed | ADM, FIN |
| UR-08 | Student | Confirm semester registration and pay the semester dues | ACA, FIN |
| UR-12 | Student | Pay dues online, download receipts and see the ledger | FIN |
| UR-35 | Accountant | Configure fees, record bank deposits, reconcile online payments, process refunds and waivers | FIN |
| UR-36 | Accountant | See ledgers, dues lists and collection reports | FIN |
