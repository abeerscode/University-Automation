# Data requirements (from the specification)

> Requirement-level view of the data. The approved, implementation-level design lives in `schema/` (one file per module) and `approvals.md`.

## 11 Data requirements

The data model holds at least the 91 entities below. Every entity that records a decision carries an approval reference, and every calculated value can be reproduced from stored data (NFR-DAT-02).

### 11.1 Entities by module

| Module | Entities |
|---|---|
| Admission (11) | Admission circular; admission unit; unit department and seats; quota category and seats; eligibility rule; applicant; applicant subject grade; application; test result; department choice; allocation (round, department, status) |
| Student (10) | Student; status history; batch and section history; readmission; suspension; withdrawal; clearance request; clearance item; document request; graduation record |
| Academic (19) | Department; program; curriculum version; course; curriculum course; prerequisite; program objective; program outcome; course outcome; CO–PO map; course equivalence; batch; section; academic term; calendar event; room; offering; registration; attendance record (incl. excused absence) |
| Examination (20) | Examination event; Examination Committee; committee member; duty assignment (setter, examiner, tabulator, invigilator); exam entry form; exam entry course; eligibility hold; admit card; exam sitting; seat allocation; mark scheme component; in-course mark; final mark per examiner; tabulation check; result (versioned); semester result; grading scale; attendance scale; unfair-means case; re-scrutiny request |
| Finance (8) | Fee type; due; payment; payment allocation; receipt; gateway callback; refund; waiver |
| Faculty and Staff (5) | Faculty; staff; external examiner; offering teacher (with component and paper part); mentor assignment |
| Administration (12) | User account; role; user role; role permission; acting appointment; verification token; approval record; audit entry; configuration parameter; notification template; notification; background job |
| Website and shared (6) | Notice; web page; web page version; uploaded document; issued document (number, QR token, status); import batch |

### 11.2 Applicant and student fields

Mandatory unless marked optional:

- Name in English (as on the SSC certificate) and in Bangla; father’s name; mother’s name.
- Date of birth; gender; nationality; birth registration or NID number (encrypted, NFR-PRV-02).
- Mobile number; email; present address; permanent address.
- Guardian: name, relation, mobile. For students also an emergency contact.
- SSC and HSC (or Dakhil/Alim, O/A Level): board or examining body, roll, registration number, year, group, GPA and subject grades.
- Photo and signature (uploaded with size and type limits).
- Blood group (optional); certificate scans (optional).

### 11.3 Retention

| Data | Kept for |
|---|---|
| Students’ academic and financial records | Permanently |
| Audit entries and approval records | Permanently |
| Applicants not admitted | 2 years after the intake, then anonymised |
| Notifications and background job logs | 1 year |
| Backups | 30 daily and 12 monthly copies (NFR-AVL-03) |

