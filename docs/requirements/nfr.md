# UAS requirements: system and non-functional

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

## 8 System requirements

These requirements apply to the UAS as a whole: its structure, how the modules work together, and the services they share.

| ID | System requirement | Pri |
|---|---|---|
| SR-01 | The UAS shall be a web application reached through a browser, with one shared database for all eight modules. | M |
| SR-02 | All modules shall use one master data set: departments, programs, curriculum versions, courses, batches, sections, students, faculty, staff, rooms and the academic calendar. No module keeps its own copy. | M |
| SR-03 | Rules that differ by department (curriculum, credits, mark schemes, grading scale, attendance thresholds, fees, class timing) shall be versioned parameters that the owning role changes without a code change. A change applies from the next semester or batch, never to published results. | M |
| SR-04 | Every request shall be checked on the server against role, department and assignment scope, with access denied by default. | M |
| SR-05 | One academic calendar shall drive every date in every module: registration, late registration, attendance lock, exam entry form, examinations, make-up days, result deadlines, fee due dates. | M |
| SR-06 | Admission closure shall, as one all-or-nothing operation per department, create the student records, rolls, IDs, sections, Year 1 Semester 1 registrations and first dues, and move applicant payments to the student ledgers. | M |
| SR-07 | Opening the registration window shall create provisional registrations and semester dues for every Active student. Confirmation follows the payment and dues rules (BR-09). | M |
| SR-08 | An eligibility service shall combine registration (Academic), attendance standing (Academic), exam entry form and dues (Fees) and disciplinary bars (Examination). It shall show the student every reason that blocks the admit card. No module blocks a student silently. | M |
| SR-09 | A published F shall add the course to the student’s backlog. The student shall be offered the retake in the exam entry form of the semester when that course is next examined. | M |
| SR-10 | Published results shall feed GPA, CGPA, promotion checks, transcripts, merit positions and graduation checks. | M |
| SR-11 | A promotion failure, dis-collegiate standing, readmission, suspension or status change shall update registrations, dues, examination lists and section placement consistently in one operation. | M |
| SR-12 | Multi-step actions (admission closure, registration, readmission, result publication, corrections) shall be all-or-nothing. Simultaneous edits to the same record shall be detected, so no user overwrites another silently. | M |
| SR-13 | An audit service shall record every sensitive action of every module in an append-only log. | M |
| SR-14 | An approval-record service shall store every paper decision under BR-41 and link it to the record it authorises. | M |
| SR-15 | A job expected to take more than 10 seconds (admission closure, registration, seat plan, result processing, large reports or imports) shall run in the background, show its state (queued, running, completed, failed) and percentage, refreshed at least every 5 seconds, without blocking other users. | M |
| SR-16 | A notification service shall send in-app and email messages, and SMS where enabled, from configurable templates (Section 12). | S |
| SR-17 | A document service shall produce PDF admit cards, receipts, grade sheets, tabulation sheets, result gazettes, transcripts, certificates, merit lists and graduation lists, each with a unique number and QR verification where Section 9 requires it, plus Excel/CSV exports. | M |
| SR-18 | An import service shall load Excel/CSV files (test marks, marks, initial data) with validation and an error report before anything is saved. | M |
| SR-19 | Online payment shall use a gateway adapter, so channels (bank gateway, mobile financial services) can be added or replaced. Callbacks shall be verified, and no card data shall be stored. | M |
| SR-20 | A file store shall keep photos, signatures and uploaded documents, with type and size limits. | M |
| SR-21 | The UAS shall use the Asia/Dhaka time zone, Gregorian dates, Taka currency and Unicode text, so Bangla names are stored and shown correctly. | M |
| SR-22 | A test environment separate from the live system shall exist. | M |
| SR-23 | The UAS shall work on the two most recent major versions of Chrome, Edge, Firefox and Safari, and on Chrome for Android and Safari for iOS on the two most recent major OS versions. | M |
| SR-24 | Every module shall give a defined, visible outcome with no partial data for: network failure, payment pending or failed, invalid import rows, duplicate submission, edit conflict, partial failure of a multi-step action, and job failure. The user sees the cause and the retry or recovery step. | M |
| SR-25 | The data model shall cover at least the entities listed in Section 11. | M |

## 10 Non-functional requirements

Each non-functional requirement has a measurable threshold, based on the sizing in A-03, and a way to verify it.

| ID | Requirement | Pri | Verification |
|---|---|---|---|
| NFR-PRF-01 | Under normal load (300 concurrent sessions), view, search, list and save pages shall respond in 2 seconds or less at the 95th percentile. | M | Load test |
| NFR-PRF-02 | Under peak load (2,000 concurrent sessions: application deadline, result publication, exam entry form deadline), the same pages shall respond in 4 seconds or less at the 95th percentile, with an error rate below 1%. | M | Load test |
| NFR-PRF-03 | A payment callback shall be processed and the ledger updated within 5 seconds at the 95th percentile. | M | Load test |
| NFR-PRF-04 | Admission closure for 480 students, registration of 2,500 students, a seat plan for 2,500 examinees and an import of 30,000 rows shall each finish in 5 minutes or less. | M | Performance test |
| NFR-PRF-05 | A report or export of up to 10,000 rows shall be ready in 60 seconds or less; a single PDF (admit card, receipt, grade sheet) in 5 seconds or less. | S | Performance test |
| NFR-PRF-06 | Public website pages and the result search shall respond in 2 seconds or less at the 95th percentile with 2,000 concurrent visitors. | M | Load test |
| NFR-AVL-01 | Availability shall be 99.5% per month during admission, registration, exam entry and result periods, and 99.0% otherwise, excluding maintenance announced 48 hours ahead. | M | Monitoring report |
| NFR-AVL-02 | A daily full backup and hourly transaction-log backups shall give a recovery point of 1 hour or less. Recovery time shall be 8 hours or less. | M | Restore drill |
| NFR-AVL-03 | Backups shall be encrypted, copied off-site, kept as 30 daily and 12 monthly copies, and restored as a test every quarter. | M | Inspection and drill |
| NFR-REL-01 | No multi-step action (SR-12) shall leave partial data after a failure; a failure injected at each step shall show full rollback. | M | Fault-injection test |
| NFR-REL-02 | A payment shall never be recorded twice: 100 repeated callbacks for one transaction create one payment. | M | Automated test |
| NFR-SEC-01 | All traffic shall use TLS 1.2 or higher; session cookies shall be Secure and HttpOnly. | M | Security scan |
| NFR-SEC-02 | Passwords shall be stored only as salted hashes from a slow algorithm (bcrypt or Argon2). | M | Code review |
| NFR-SEC-03 | Before each release the UAS shall pass a security test against the OWASP Top 10 with no open critical or high finding. | M | Penetration test report |
| NFR-SEC-04 | Personal data, uploaded documents and backups shall be encrypted at rest. | M | Inspection |
| NFR-SEC-05 | Sign-in, password reset, admission result search and document verification shall be rate limited to 10 requests per minute per address. | M | Automated test |
| NFR-SEC-06 | Audit entries shall be kept permanently and be readable only by the System Administrator, Registrar and Controller. | M | Inspection |
| NFR-SEC-07 | Semester-final marks shall be hidden from everyone except their examiner until both examiners have submitted, and from students until publication. | M | Role test |
| NFR-PRV-01 | Each role shall see only the personal data it needs. Every access to a student’s documents, transcript or NID is logged. | M | Role test and log review |
| NFR-PRV-02 | The NID or birth registration number shall be stored encrypted and shown only to the Admission Committee and the Registrar’s office. | M | Inspection |
| NFR-PRV-03 | Records of applicants who were not admitted shall be anonymised 2 years after the intake. Student academic, financial and audit records are kept permanently. | M | Retention test |
| NFR-PRV-04 | The application form shall show a data-use notice that the applicant accepts. No marks, grades or amounts are sent by SMS. | M | Review |
| NFR-PRV-05 | A critical security alert shall reach the System Administrator within 15 minutes, and every incident is logged with time, cause and action. | S | Alert test |
| NFR-USA-01 | All applicant and student tasks shall work at a 360 px screen width without horizontal scrolling. | M | Device test |
| NFR-USA-02 | The applicant and student portals and the website shall meet WCAG 2.1 level AA for contrast, keyboard use and form labels. | S | Accessibility audit |
| NFR-USA-03 | After 30 minutes of training, at least 90% of a sample of 5 or more teachers shall record a class’s attendance and enter a course’s marks within 10 minutes. | S | Usability test |
| NFR-USA-04 | Every error message shall state the cause and the corrective action. The interface is in English; Bangla text is stored and shown correctly. | M | Inspection |
| NFR-MNT-01 | A change to a configurable parameter shall need no software deployment. | M | Demonstration |
| NFR-MNT-02 | Calculation logic (grades, GPA, CGPA, promotion, attendance standing, third-examiner rule, eligibility, fees) shall have automated tests with at least 80% line coverage, run before each release. | M | Coverage report |
| NFR-MNT-03 | The system shall expose health checks and alert within 5 minutes when a service is down. | S | Monitoring test |
| NFR-DAT-01 | Referential integrity shall be enforced in the database; no student, course, result or payment record can be deleted while referenced. | M | Database test |
| NFR-DAT-02 | Every calculated result shall be reproducible from stored marks and the scale versions stored with it. | M | Recalculation test |
| NFR-INT-01 | A gateway callback shall be accepted only after its signature or token is verified; an invalid callback is rejected and logged. | M | Gateway test |
| NFR-INT-02 | A payment shall be identified by the gateway transaction ID; a repeated callback with the same ID changes nothing. | M | Gateway test |
| NFR-INT-03 | A payment with no final status after 30 minutes shall be checked against the gateway every 10 minutes for 24 hours, then marked Unconfirmed for the Accountant. | M | Gateway test |
| NFR-INT-04 | If the gateway is unavailable, the system shall tell the user, leave dues unchanged, and allow a later retry or a bank deposit. | M | Gateway test |
| NFR-INT-05 | A callback amount that differs from the dues chosen shall be held as a mismatch and listed in the reconciliation report. | M | Gateway test |
| NFR-INT-06 | Each online payment shall store transaction ID, amount, status and time. No card data is stored. | M | Gateway test |
| NFR-INT-07 | Email and SMS shall be sent through a queue; a failed message is retried after 5, 15 and 60 minutes, then marked Failed. | S | Provider test |
| NFR-INT-08 | A message failure shall never block or roll back the business action; the in-app notice stays available. | M | Provider test |
| NFR-INT-09 | The system shall log delivery status per message and never send the same event message twice to one recipient. | S | Provider test |
| NFR-INT-10 | A verification code for an email or mobile number shall expire after 10 minutes and allow 5 attempts. | M | Provider test |
