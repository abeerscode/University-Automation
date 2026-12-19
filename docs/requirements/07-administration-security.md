# UAS requirements: Administration and Security (SEC)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** SEC  
**Release:** 1 Foundation  
**Business rules used most:** BR-01, BR-41, BR-42, BR-43 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.7 Administration and Security (SEC)

This module controls who can do what, holds the configuration, records approvals and keeps the audit trail for every module.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-SEC-01 | The system shall sign users in with username and password. A password has at least 10 characters, with upper case, lower case and a digit, and is not on a common-password list. A reset link by email or SMS is valid for 30 minutes. A session times out after 30 minutes without activity, and an account locks for 15 minutes after 5 failed sign-ins. | M |
| FR-SEC-02 | The system shall require multi-factor authentication for the Registrar, Controller, Accountant, System Administrator and Examination Committee chairmen. | S |
| FR-SEC-03 | The system shall enforce role-based access with department and assignment scope, through a configurable permission matrix. | M |
| FR-SEC-04 | The system shall create applicant and student accounts automatically. The System Administrator creates staff, faculty and external examiner accounts. A person may hold several roles. Accounts are deactivated, never deleted. | M |
| FR-SEC-05 | On a written order with a reference, the System Administrator shall record an acting appointment: a user holds the Registrar, Controller, Chairman or Accountant role for a date range. The acting user signs in with their own account, the audit log records “acting for”, and the role ends automatically. | M |
| FR-SEC-06 | The system shall enforce the separation of duties of BR-43. | M |
| FR-SEC-07 | The system shall keep an append-only audit log of who, what, when, old value and new value for: marks and results; attendance after the edit window; status, batch and section changes; readmissions; holds and releases; dues, payments, refunds and waivers; roles and acting appointments; configuration; and exports of personal data. | M |
| FR-SEC-08 | The system shall provide a configuration area for the parameters of Section 13. Changes are versioned, logged and apply from the next semester or batch. | M |
| FR-SEC-09 | The system shall record approval records under BR-41, with an optional scanned copy, and link each to the record it authorises. | M |
| FR-SEC-10 | The system shall publish notices university-wide or per department in the portals, and send them by email (and SMS where enabled). A notice marked public also appears on the website after approval (FR-WEB-03). | M |
| FR-SEC-11 | The system shall show dashboards of counts and trends for the Registrar, Controller, Chairmen and Accountant. | S |
| FR-SEC-12 | Excel and PDF export shall be allowed only to permitted roles, and every export of personal data is logged. | M |
| FR-SEC-13 | The system shall provide backup and restore tools and show the backup status to the System Administrator. | M |
| FR-SEC-14 | The system shall import the data of every batch running at go-live through the import service (SR-18): students with status, batch, section, roll and ID; curriculum versions; course results of every attempt; and outstanding dues as opening balances. Imported results are stored as published, locked and marked Migrated. The system recomputes each CGPA and lists every difference from the official tabulation for the Controller to settle before go-live. | M |
| FR-SEC-15 | The System Administrator shall maintain the notification templates of Section 12 per channel. | S |
| FR-SEC-16 | The system shall archive the records of graduated batches without deleting any history. | C |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-32 | Registrar | See university-wide dashboards and reports | SEC |
| UR-39 | System Administrator | Manage users, roles and acting appointments; configure parameters; run imports and backups; review audit logs | SEC |
| UR-40 | All users | Sign in securely, reset a password, receive notifications, and export the reports they are allowed to see | SEC |
