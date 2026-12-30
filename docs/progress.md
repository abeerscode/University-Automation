# UAS build progress

<!-- status bar: start (written by tools/progress-bar.sh, not by hand) -->

**██████████░░░░░░░░░░ 50% done** (91 of 180 items, 14 blocked)

| Part | Progress | Done | Blocked |
|---|---|---|---|
| Phase 0: Bootstrap | ████████████████████ 100% | 9 of 9 | 0 |
| Release 1: Foundation | ████████████████░░░░ 84% | 37 of 44 | 4 |
| Release 2: Academics and fees | ████████████████░░░░ 81% | 39 of 48 | 0 |
| Release 3: Examinations and results | ██░░░░░░░░░░░░░░░░░░ 12% | 6 of 48 | 0 |
| Release 4: Admission and website | ░░░░░░░░░░░░░░░░░░░░ 0% | 0 of 31 | 10 |

<!-- status bar: end -->

> Claude keeps this file current: tick an item only when its Definition of Done (CLAUDE.md) is met, in the same commit as the work (find it with `git log --grep=<ID>`).
> After ticking or blocking an item, run `bash tools/progress-bar.sh`: it counts the items and updates the status bar above.
> Work top to bottom. FR items of a group may start only after that group's SCHEMA key is approved (the migration hook enforces it).
> A blocked item stays unticked: add `BLOCKED: <reason> (questions.md Q-nn)` and move to the next item.

## Phase 0: Bootstrap (one time, run `/bootstrap-solution`)

- [x] **B-01** Remove the UA.API project (the UAS is cookie-based MVC only). Done when this kit was prepared.
- [x] **B-02** Turn both test projects into xUnit v3 test projects; add Testcontainers.MsSql to DataAccess.Tests; versions in Directory.Packages.props (`fa18350`)
- [x] **B-03** Add Directory.Build.props (nullable, implicit usings, latest C#, analyzers) and confirm `dotnet build` is clean (`72eb848`)
- [x] **B-04** Framework: IClock (Asia/Dhaka), exception types, ICurrentUser contract, role and module constants (`27dfd6e`)
- [x] **B-05** Entities/Common: base entity and auditable base with RowVersion (`f7c25cb`)
- [x] **B-06** DataAccess: IRepository<T>/Repository<T>, IUnitOfWork/UnitOfWork, configuration folder, interceptor skeleton (`503a3ad`)
- [x] **B-07** Web.UI: cookie authentication + UseAuthentication, authorization policy skeleton, BusinessRuleException filter, layout with module navigation (`2abd4b2`)
- [x] **B-08** Local tool manifest with dotnet-ef; verify `dotnet ef` runs against the Docker SQL Server (`fa18350`)
- [x] **B-09** `.claude/hooks/check-architecture.sh` passes and the Stop hook runs green (`2abd4b2`)

## Release 1: Foundation

### Administration and Security — `docs/requirements/07-administration-security.md`

- [x] **SCHEMA SEC1** Design the tables for users, roles, approvals, audit, configuration, notices, notifications, jobs, documents in `docs/database/schema/07-administration-security.md` → **stop and wait for approval** of `SEC1` in `docs/database/approvals.md`
- [x] **FR-SEC-01** (M) Sign users in with username and password (automated web tests in UA.Web.UI.Tests, ADR-0011)
- [x] **FR-SEC-03** (M) Enforce role-based access with department and assignment scope, through a configurable… (assignment scope: each module checks its own assignments; nobody widens a role they hold themselves: Q-15, the approval of such a change comes with SEC1e)
- [ ] **FR-SEC-04** (M) Create applicant and student accounts automatically (accounts by the System Administrator are done) BLOCKED: imported students get their account with IMPORT-2; the automatic accounts of applicants and new students wait for FR-ADM-02
- [x] **FR-SEC-05** (M) On a written order with a reference, the System Administrator shall record an acting appointment
- [x] **FR-SEC-06** (M) Enforce the separation of duties of BR-43 (nobody decides on their own entry or extends their own access; the examiner rules come with FR-EXM)
- [x] **FR-SEC-07** (M) Keep an append-only audit log of who, what, when, old value and new value for (each module adds its tables to `AuditedTables`; attendance only after the edit window, FR-ACA; exports with FR-SEC-12)
- [x] **FR-SEC-08** (M) Provide a configuration area for the parameters of Section 13 (the single values; the scales, schemes and fees come with ACA1, ACA2, EXM1, ADM1, FIN1 and STU2; limits of the values: Q-13, Q-24, Q-25 and Q-26 applied, what counts as a large change: Q-37)
- [x] **FR-SEC-09** (M) Record approval records under BR-41, with an optional scanned copy, and link each to the record…
- [x] **FR-SEC-10** (M) Publish notices university-wide or per department in the portals, and send them by email (and… (SMS is off until a provider is chosen, Q-02)
- [x] **FR-SEC-12** (M) Excel and PDF export shall be allowed only to permitted roles, and every export of personal data… (Excel, CSV and PDF: `Exporter`, `_ExportButtons`, with the audit log and the students as first lists; each later list adds its own export with its module)
- [x] **FR-SEC-13** (M) Provide backup and restore tools and show the backup status to the System Administrator (deferred to the deployment phase, questions.md Q-17: nothing is backed up until the server is set up, `docs/operations/backup-and-restore.md`)
- [ ] **FR-SEC-14** (M) Import the data of every batch running at go-live through the import service (SR-18) BLOCKED: the target tables come with ACA1, STU1, FIN1 and EXM1 (built as IMPORT-1 and the later parts); Excel files with ClosedXML (ADR-0013)

- [x] **SCHEMA SEC1a** Add the scope of an approval record and the authorisation of privileged roles (Q-10, Q-11) to `docs/database/schema/07-administration-security.md` → **stop and wait for approval** of `SEC1a` in `docs/database/approvals.md`
- [x] **Q-10, Q-11** (after SEC1a) Ask for the scope of a university-level decision and check it; give a privileged role only with an approval record

*Should / Could items, after the Musts above:*

- [x] **FR-SEC-02** (S) Require multi-factor authentication for the Registrar, Controller, Accountant, System… (a code by email or SMS, questions.md Q-18; the committee chairmen get their role with FR-EXM-02)
- [ ] **SCHEMA SEC1b** Add authenticator codes (TOTP) for the roles that require a second step, a per-role choice of method, and the audited reset of a lost authenticator (Q-18, Q-28) to `docs/database/schema/07-administration-security.md` → **stop and wait for approval** of `SEC1b` in `docs/database/approvals.md`; needed before production for privileged accounts (design ready, waiting for approval)
- [x] **SCHEMA SEC1c** Add the list of which body may order which appointment, changed only with a Syndicate decision and a second System Administrator's confirmation (Q-12, Q-19 to Q-23) to `docs/database/schema/07-administration-security.md` → **stop and wait for approval** of `SEC1c` in `docs/database/approvals.md`
- [x] **Q-12, Q-19 to Q-23** (after SEC1c) Check who ordered an appointment against the list, and change the list only with a Syndicate decision and a second System Administrator (page Administration → Who may order appointments)
- [ ] **SCHEMA SEC1d** Let an authorised role reassign or discard the notice draft of somebody else, with the new status Discarded (Q-14) in `docs/database/schema/07-administration-security.md` → **stop and wait for approval** of `SEC1d` in `docs/database/approvals.md` (design ready, waiting for approval)
- [ ] **SCHEMA SEC1e** Add approved and versioned changes of the permission matrix, with a way to give back a permission (Q-15) in `docs/database/schema/07-administration-security.md` → **stop and wait for approval** of `SEC1e` in `docs/database/approvals.md` (design ready, waiting for approval)
- [ ] **FR-SEC-11** (S) Show dashboards of counts and trends for the Registrar, Controller, Chairmen and Accountant (the students are counted for the Registrar, Chairmen and Coordinators) BLOCKED: the rest needs the tables of ACA2, FIN1 and EXM1, and trends need a chart library (UI-36, an ADR)
- [x] **FR-SEC-15** (S) The System Administrator shall maintain the notification templates of Section 12 per channel
- [ ] **FR-SEC-16** (C) Archive the records of graduated batches without deleting any history BLOCKED: needs the batches of ACA1 and the graduates of STU2

### User interface — `docs/requirements/ui.md`

- [x] **UI-04 to UI-09, UI-65, UI-66, UI-69** Theme: CSS files with the colours as variables, the old site.css rules moved, and the development page with every part (`/Development/Parts`, development only)
- [x] **UI-10 to UI-25** Shared layouts: portal with the side menu and submenus, sign-in box, public top menu and footer (the public pages About, Departments, Admission, Results and Contact are placeholders until FR-WEB-01, FR-WEB-04, FR-WEB-05)
- [x] **UI-37 to UI-64, UI-67, UI-68** Shared parts: table, filter line, page numbers, labels, buttons, form fields, boxes, messages, confirmation, formats, error pages, printing, session warning (sorting of UI-40: `uas-sort` on a heading, used by the lists of students, accounts and employees; entry tables of UI-45: `<entry-cell>` with `entry-table.js`, for the marks and attendance pages; steps of UI-55: `_Steps`, used by the student profile, for the admission form)
- [x] **UI-01 to UI-03** Move the existing pages (sign-in, notices, Administration) to the new layouts and parts (the sign-in pages were already in the sign-in layout; status colours in `StatusLabels`)
- [x] **UI-26, UI-34** Dashboard frame, with the System Administrator's boxes (which messages and audit entries count: questions.md Q-30), and the first boxes of UI-30 and UI-31: students per batch or department by status, notices to approve and records with missing data. The other boxes and dashboards come with their modules and FR-SEC-11

### Academic Management: core — `docs/requirements/03-academic-management.md`

- [x] **SCHEMA ACA1** Design the tables for departments, programs, curricula, outcomes, equivalence, calendar, batches, sections, rooms, offerings in `docs/database/schema/03-academic-management.md` → **stop and wait for approval** of `ACA1` in `docs/database/approvals.md`
- [x] **FR-ACA-01** (M) Store each department and program (page Academics → Departments and programs; sections for seats that are not a multiple of the section size: Q-31)
- [x] **FR-ACA-02** (M) Hold curriculum versions per program, each with its Academic Council approval reference (page Academics → Curricula; withdrawing an approved version: Q-32)
- [x] **FR-ACA-04** (M) For each pair of curriculum versions of a program, the Chairman shall approve an equivalence… (page Academics → Course equivalences; readmission, retake and improvement use it with STU2 and FR-EXM-21)
- [x] **FR-ACA-05** (M) The Registrar shall set the academic calendar per semester (page Academics → Academic calendar; the registration dates are counted from the start of teaching: Q-34 applied, adjusting them by hand waits for Q-36; a holiday moves the make-up days: Q-35 applied)
- [x] **FR-ACA-06** (M) Each year the system shall create the new batch of every department, with the configured seats… (page Academics → Batches and sections, and a job in January; the students of a batch come with STU1)
- [x] **FR-ACA-07** (M) For each semester the system shall generate offerings for every section from the batch’s curriculum (page Academics → Offerings, for semesters with a published calendar; the limits of a manual adjustment: Q-39; teachers come with FR-FAC-05)
- [x] **FR-ACA-10** (M) Keep a room master (page Academics → Rooms)

*Should / Could items, after the Musts above:*

- [x] **FR-ACA-03** (S) Each curriculum version shall store the program educational objectives and program outcomes (POs) (page Academics → Curricula → Objectives and outcomes; also written after the approval, then switched off with a reason instead of removed; the lock once an attainment is computed comes with FR-EXM-28)

### Faculty and Staff: profiles — `docs/requirements/06-faculty-staff.md`

- [x] **SCHEMA FAC1** Design the tables for faculty, staff and external examiners in `docs/database/schema/06-faculty-staff.md` → **stop and wait for approval** of `FAC1` in `docs/database/approvals.md`
- [x] **FR-FAC-01** (M) Keep a faculty profile (page Faculty → Faculty and staff; everyone sees the own profile under My account; email and phone are those of the account)
- [x] **FR-FAC-02** (M) Record faculty type (the type is recorded; as a teacher such a person reaches no list, report or export: Q-40; the class lists come with FR-FAC-05 and FR-FAC-07, the end of the account 30 days after the last result with the publication of results in FR-EXM)
- [x] **FR-FAC-03** (M) Every faculty and staff member shall carry a unique employee reference, so the future HR module… (unique over teachers and staff; typed as the university uses it)
- [x] **FR-FAC-04** (M) Keep a profile of each non-faculty staff member (the same page, with the offices under Faculty → Offices)

### Data import, part 1

- [x] **IMPORT-1** FR-SEC-14: import curricula, batches and sections of the running batches and reconcile counts (page Administration → Data import; curricula arrive as drafts that the Registrar approves; the batch of the go-live year: Q-41)

## Release 2: Academics and fees

### Student Management: records — `docs/requirements/02-student-management.md`

- [x] **SCHEMA STU1** Design the tables for students, status and batch/section history in `docs/database/schema/02-student-management.md` → **stop and wait for approval** of `STU1` in `docs/database/approvals.md`
- [x] **FR-STU-01** (M) Keep the student record (page Students → Student records; the students of new batches come with FR-ADM-02)
- [x] **FR-STU-02** (M) Every student shall have a permanent ID and roll (BR-04) that never change
- [x] **FR-STU-03** (M) Manage the statuses of BR-44 (Student records → Change status: Suspended, Studentship cancelled and Expelled, corrections and taking back; readmission, return, withdrawal, graduation and conferment are entered in their own steps, FR-STU-07 to FR-STU-12, FR-STU-20 and FR-STU-21)
- [x] **FR-STU-04** (M) A student who is not Active shall get no registration, no new semester dues and no exam entry (new tests owed until 50%)
- [x] **FR-STU-05** (M) Keep the admission batch, the current batch, the current section and every move, with dates and…
- [x] **FR-STU-06** (M) Only the Department Coordinator shall change a section, outside readmission placement, with the… (Student records → Change section; Q-56)
- [ ] **FR-STU-15** (M) The student portal shall show
- [x] **FR-STU-17** (M) List and search students by ID, name, department, batch, section, year-semester and status

*Should / Could items, after the Musts above:*

- [x] **FR-STU-16** (S) Students shall edit only phone, address and photo (also: let the Registrar correct, with an approval, the admission date and the number of earlier readmissions of an imported student; the email address of a student needs an approval, STU1 open point 10). The codes that verify a new phone or email address come with SMS (Q-02, Q-72)

### Academic Management: registration, routine, attendance — `docs/requirements/03-academic-management.md`

- [x] **SCHEMA ACA2** Design the tables for registrations, class routine, attendance, excused absence in `docs/database/schema/03-academic-management.md` → **stop and wait for approval** of `ACA2` in `docs/database/approvals.md` (migration `ACA2_RegistrationAttendance`; new tests owed until 50%)
- [x] **FR-ACA-08** (M) Run registration under BR-09 (new tests owed until 50%)
- [x] **FR-ACA-09** (M) After the last registration day, the system shall list unregistered Active students for the… (new tests owed until 50%)
- [x] **FR-ACA-11** (M) The department shall prepare the class routine (offering, teacher, room, day, time) within the… (new tests owed until 50%)
- [x] **FR-ACA-12** (M) The assigned teacher shall record attendance for each class held (new tests owed until 50%)
- [x] **FR-ACA-13** (M) The Coordinator shall record an excused absence with the medical certificate (new tests owed until 50%)
- [x] **FR-ACA-14** (M) Compute each student’s attendance per course and the semester average, and show the standing… (new tests owed until 50%)
- [x] **FR-ACA-15** (M) Convert each course’s attendance to marks by the BR-12 scale and pass the value, with the scale… (new tests owed until 50%)
- [ ] **FR-ACA-16** (M) Flag students whose prerequisite course is not passed, without blocking them (BR-08)
- [ ] **FR-ACA-17** (M) Provide the academic reports of Section 12 (part done: class lists, unregistered students, attendance and routine are built; the PO attainment comes with ACA3)

*Should / Could items, after the Musts above:*

- [x] **FR-ACA-18** (S) Notify students and teachers of registration status, routine changes and attendance-standing changes (new tests owed until 50%)

### Faculty and Staff: assignments — `docs/requirements/06-faculty-staff.md`

- [x] **SCHEMA FAC2** Design the tables for offering teachers, mentors in `docs/database/schema/06-faculty-staff.md` → **stop and wait for approval** of `FAC2` in `docs/database/approvals.md` (migrations `FAC2_TeachersMentors`, `FAC2_KeyName`; new tests owed until 50%)
- [x] **FR-FAC-05** (M) The department shall assign one or more teachers to each offering, including teachers of other… (page Faculty → Teachers of offerings; new tests owed until 50%)
- [x] **FR-FAC-06** (M) Record external examiners and external committee members from other universities, with limited… (new tests owed until 50%)
- [ ] **FR-FAC-07** (M) The faculty portal shall show assigned offerings, class lists (regular students only), personal… (part done: offerings, class lists, routine, attendance, notices, committees and examiner duties are built; the marks come with FR-EXM-12, the invigilation with FR-EXM-10)
- [ ] **FR-FAC-08** (M) Only the assigned teacher shall enter attendance and in-course marks for an offering, and only… (part done: the attendance is built; the marks come with FR-EXM-12 and FR-EXM-13)
- [x] **FR-FAC-09** (M) Keep faculty status (Active, On leave, Left), which controls new assignments, and support… (replacing and taking off with history on the same page; the weekly classes go with it; new tests owed until 50%)

*Should / Could items, after the Musts above:*

- [ ] **FR-FAC-10** (S) The department shall assign a mentor to each section, who follows the section’s attendance,… (part done: the assignment and the attendance are built; the results come with FR-EXM-17, the promotion with FR-STU-08)
- [x] **FR-FAC-11** (S) Report teaching load (credit hours) and examination duties per teacher per semester (page Faculty → Teaching load; the own load of a teacher comes with FR-FAC-07; new tests owed until 50%)

### Fees and Finance — `docs/requirements/05-fees-finance.md`

- [x] **SCHEMA FIN1** Design the tables for fee types, dues, payments, receipts, callbacks, refunds, waivers in `docs/database/schema/05-fees-finance.md` → **stop and wait for approval** of `FIN1` in `docs/database/approvals.md` (migrations `FIN1_FeesFinance`, `FIN1_FeeTypeChecks`; new tests owed until 50%)
- [x] **FR-FIN-01** (M) The Accountant shall configure the fee types of BR-37 per department, with amount, unit (per… (new tests owed until 50%)
- [x] **FR-FIN-02** (M) A student pays the rates of the batch they currently belong to (new tests owed until 50%)
- [ ] **FR-FIN-03** (M) Create dues automatically (part done: semester fee and late fine are built; the other causes come with their modules)
- [x] **FR-FIN-04** (M) A student who is not Active shall get no new semester dues (new tests owed until 50%)
- [x] **FR-FIN-05** (M) Accept online payment through the gateway, with the states pending, successful, failed and… (new tests owed until 50%)
- [x] **FR-FIN-06** (M) The Accountant shall record each deposit at the university’s bank booth with the bank slip number (new tests owed until 50%)
- [x] **FR-FIN-07** (M) Every payment shall get a numbered receipt (PDF) (new tests owed until 50%)
- [x] **FR-FIN-08** (M) Each due shall be paid in full (new tests owed until 50%)
- [ ] **FR-FIN-09** (M) Keep a ledger for each student and applicant (part done: students are built; applicants come with ADM1)
- [ ] **FR-FIN-10** (M) A due becomes overdue the day after its due date (part done: the registration is blocked; the admit card comes with FR-EXM-05, the clearance with STU2)
- [x] **FR-FIN-11** (M) Payments and ledger entries shall never be edited (new tests owed until 50%)
- [x] **FR-FIN-12** (M) When money must be returned, the Accountant shall record a reversing entry and a refund with… (new tests owed until 50%)
- [x] **FR-FIN-13** (M) Provide a gateway reconciliation report comparing gateway settlements with recorded payments,… (new tests owed until 50%)
- [x] **FR-FIN-14** (M) Apply the late fine once per late action, from the calendar dates (BR-39) (new tests owed until 50%)
- [x] **FR-FIN-16** (M) Provide the finance reports of Section 12 (new tests owed until 50%)
- [x] **FR-FIN-17** (M) The payment gateway’s service charge, if any, is paid by the payer (new tests owed until 50%)

*Should / Could items, after the Musts above:*

- [x] **FR-FIN-15** (S) Record a full or half free-studentship as a reduction of a student’s semester fee for one… (new tests owed until 50%)

### Data import, part 2

- [x] **IMPORT-2** FR-SEC-14: import students and outstanding dues as opening balances (new tests owed until 50%)

## Release 3: Examinations and results

### Examination and Results — `docs/requirements/04-examination-results.md`

- [x] **SCHEMA EXM1** Design the tables for examination events, committees, duties, entry forms, holds, sittings, seats, marks, results, scales, cases, issued documents (FR-WEB-09) in `docs/database/schema/04-examination-results.md` → **stop and wait for approval** of `EXM1` in `docs/database/approvals.md` (migration `EXM1_ExaminationResults`; new tests owed until 50%)
- [x] **FR-EXM-01** (M) Only the Controller shall create examination events (semester-final, special examination) inside… (new tests owed until 50%)
- [x] **FR-EXM-02** (M) Record each Examination Committee (BR-30) (new tests owed until 50%)
- [x] **FR-EXM-03** (M) The committee chairman shall assign, per course, 2 question setters, the first and second… (new tests owed until 50%)
- [x] **FR-EXM-04** (M) In the window of the calendar, each registered student shall submit the exam entry form (BR-33) (new tests owed until 50%)
- [ ] **FR-EXM-05** (M) Check eligibility for each student under BR-33 and issue the admit card (PDF) with photo,…
- [ ] **FR-EXM-06** (M) Generate the semester-final routine from the registered courses and the examination period, with…
- [ ] **FR-EXM-07** (M) Detect each clash between a student’s regular and retake, improvement or special examinations (Q-35: when a holiday is declared on a make-up day, its papers move to the next working day and the students are told)
- [ ] **FR-EXM-08** (M) Generate seat plans from hall rows, columns and capacity, so that side-by-side seats hold…
- [ ] **FR-EXM-09** (M) Print an attendance sheet per sitting and hall
- [x] **FR-EXM-11** (M) Store mark schemes per department and course type (BR-13 to BR-15), versioned, with components…
- [ ] **FR-EXM-12** (M) The course teacher shall enter in-course marks per component, by screen or Excel import, with…
- [ ] **FR-EXM-13** (M) Each examiner shall enter whole marks per script for their own part
- [ ] **FR-EXM-14** (M) For project, thesis, internship and viva voce courses, the system shall take marks from the…
- [ ] **FR-EXM-15** (M) Compute totals, grades, grade points, GPA and CGPA, and produce the tabulation sheet
- [ ] **FR-EXM-16** (M) The committee chairman shall submit the result to the Controller once both tabulators confirm
- [ ] **FR-EXM-17** (M) Support the result statuses
- [ ] **FR-EXM-18** (M) Apply BR-18
- [ ] **FR-EXM-19** (M) Keep each student’s backlog (F courses, attempts used) and improvement eligibility (courses at…
- [ ] **FR-EXM-20** (M) After the Year 4, Semester 2 result, the system shall list students eligible for the special…
- [ ] **FR-EXM-21** (M) When a retake or improvement course has no equivalent in the current curriculum, the committee…
- [ ] **FR-EXM-22** (M) Only the Controller shall correct a published result, with a reason and an approval reference
- [ ] **FR-EXM-24** (M) The examination office shall record an unfair-means report, which sets the course result to Withheld
- [ ] **FR-EXM-25** (M) Produce the semester grade sheet, tabulation sheet, result gazette per batch and semester,…
- [ ] **FR-EXM-26** (M) Store the grading scale per department, pre-filled with BR-18, and keep the grading and… (part done: the scale is built; the versions kept with each result come with FR-EXM-17)
- [ ] **FR-EXM-30** (M) Provide the examination reports of Section 12

*Should / Could items, after the Musts above:*

- [ ] **FR-EXM-10** (S) The Controller shall assign invigilators to each hall and sitting, and each teacher sees their…
- [ ] **FR-EXM-23** (S) Within 15 working days of publication, a student shall apply online for re-scrutiny of a theory…
- [ ] **FR-EXM-27** (S) Compute merit positions under BR-26 for the graduation list
- [ ] **FR-EXM-28** (S) A teacher shall map each mark component or final-exam question to course outcomes
- [ ] **FR-EXM-29** (S) Send the examination notifications of Section 12

### Student Management: readmission, clearance, graduation — `docs/requirements/02-student-management.md`

- [ ] **SCHEMA STU2** Design the tables for readmission, suspension, withdrawal, clearance, document requests, graduation in `docs/database/schema/02-student-management.md` → **stop and wait for approval** of `STU2` in `docs/database/approvals.md` (design ready, waiting for approval)
- [ ] **FR-STU-07** (M) Support readmission (BR-24)
- [ ] **FR-STU-08** (M) After each Semester 2 result, the system shall run the promotion check (BR-23) and list the…
- [ ] **FR-STU-09** (M) Students who are dis-collegiate (BR-11), or who did not sit a semester’s examinations because of…
- [ ] **FR-STU-10** (M) When the next batch reaches the year-semester to be repeated, the system shall place each…
- [ ] **FR-STU-11** (M) When a Suspended student’s end date passes, the Registrar shall record the return
- [ ] **FR-STU-12** (M) A student shall apply online for withdrawal
- [ ] **FR-STU-13** (M) List for the Registrar each student who meets a cancellation cause of BR-44
- [ ] **FR-STU-14** (M) Warn the Chairman and the Registrar on 1 January of the seventh year of a student’s 7-year…
- [ ] **FR-STU-18** (M) Students shall request a transcript, testimonial, provisional or original certificate, duplicate…
- [ ] **FR-STU-19** (M) Run a clearance request to each office of BR-38
- [ ] **FR-STU-20** (M) Run the graduation check (BR-25) after each final result, produce the graduation list for the…
- [ ] **FR-STU-21** (M) When the Syndicate’s conferment is recorded with its reference, the system shall set Alumni and…

*Should / Could items, after the Musts above:*

- [ ] **FR-STU-22** (S) Produce ID card data and print files for new and replacement cards

### Academic Management: PO attainment — `docs/requirements/03-academic-management.md`

- [ ] **SCHEMA ACA3** Design the tables for attainment results (if new tables are needed) in `docs/database/schema/03-academic-management.md` → **stop and wait for approval** of `ACA3` in `docs/database/approvals.md` (design ready, waiting for approval)

*Should / Could items, after the Musts above:*

- [ ] **FR-ACA-19** (S) From CO attainment (FR-EXM-28) and the CO–PO mapping, the system shall report PO attainment per…

### Data import, part 3

- [ ] **IMPORT-3** FR-SEC-14: import results of every attempt; list CGPA differences from the official tabulation for the Controller

## Release 4: Admission and website

### Admission — `docs/requirements/01-admission.md`

- [ ] **SCHEMA ADM1** Design the tables for circulars, units, eligibility rules, applicants, applications, results, choices, allocations in `docs/database/schema/01-admission.md` → **stop and wait for approval** of `ADM1` in `docs/database/approvals.md` (design ready, waiting for approval)
- [ ] **FR-ADM-01** (M) Let the Admission Committee create a circular per intake
- [ ] **FR-ADM-02** (M) Let applicants register and sign in with a verified mobile number or email (NFR-INT-10)
- [ ] **FR-ADM-03** (M) Provide an online application with the fields of Section 11.2, photo and signature
- [ ] **FR-ADM-04** (M) On submission, the system shall check the BR-27 rules of every department in the unit and show…
- [ ] **FR-ADM-05** (M) For O/A Level and foreign results, the applicant shall enter subjects and grades and upload…
- [ ] **FR-ADM-06** (M) Block a second application of the same person (same SSC and HSC roll, board and year) to the…
- [ ] **FR-ADM-07** (M) Mark an application complete only after the application fee is paid, and issue a receipt
- [ ] **FR-ADM-08** (M) Generate an admit card (PDF) for each complete application, with applicant ID, test roll, photo,…
- [ ] **FR-ADM-09** (M) Show the applicant the status of each application
- [ ] **FR-ADM-10** (M) Import test marks (applicant ID, marks, present or absent) from Excel/CSV, with validation and…
- [ ] **FR-ADM-11** (M) Produce the merit list of each unit by test marks with the BR-28 tie rules, list every tie it…
- [ ] **FR-ADM-12** (M) In the choice window, each selected applicant shall rank the departments of the unit they are…
- [ ] **FR-ADM-13** (M) Allocate seats round by round, by merit and choice, filling quota seats from their categories first
- [ ] **FR-ADM-14** (M) An allocated applicant shall pay the admission fee by the deadline and present original documents
- [ ] **FR-ADM-15** (M) When an applicant confirms admission in one unit, the system shall cancel that applicant’s…
- [ ] **FR-ADM-16** (M) On the admission closure date, the system shall run SR-06 for each department
- [ ] **FR-ADM-17** (M) A payment with no final status shall be checked against the gateway (NFR-INT-03)
- [ ] **FR-ADM-20** (M) Provide the admission reports of Section 12, with Excel and PDF export

*Should / Could items, after the Musts above:*

- [ ] **FR-ADM-18** (S) An admitted applicant may cancel admission before closure
- [ ] **FR-ADM-19** (S) Send the admission notifications of Section 12

### University Website — `docs/requirements/08-university-website.md`

> **WEBSITE BARRIER (product owner, 2026-12-27).** Do not start any item of this section, also not when `WEB1` is approved.
> Only the product owner removes this barrier.
> - **Exception:** when an item of another module produces something that visitors must see, build only that public part, together
>   with that item, and note it here. Expected: the circular and the result search with Admission (FR-WEB-04, FR-WEB-05), the
>   applicant sign-in link with FR-ADM-02 (FR-WEB-06), public examination dates and the document check with Examinations
>   (FR-WEB-03, FR-WEB-09).
> - **When every other module is complete:** stop and ask the product owner for permission to build the website.

- [ ] **SCHEMA WEB1** Design the tables for pages, page versions, page editors in `docs/database/schema/08-university-website.md` → **stop and wait for approval** of `WEB1` in `docs/database/approvals.md` (design ready, waiting for approval; the issued documents come with EXM1: SEC1, open point 9) BLOCKED: website barrier
- [ ] **FR-WEB-01** (M) Provide one central website, open without sign-in BLOCKED: website barrier
- [ ] **FR-WEB-02** (M) Each department shall have a page that only its Chairman and Coordinator can edit, after… BLOCKED: website barrier
- [ ] **FR-WEB-03** (M) Show notices marked public, including examination routines, special-examination dates and… BLOCKED: website barrier (exception above)
- [ ] **FR-WEB-04** (M) Show the current admission circular, deadlines and apply link, taken automatically from the… BLOCKED: website barrier (exception above)
- [ ] **FR-WEB-05** (M) A visitor shall search an admission result with applicant ID and date of birth, and see only… BLOCKED: website barrier (exception above)
- [ ] **FR-WEB-06** (M) Link to the applicant, student, faculty and staff sign-in pages BLOCKED: website barrier (exception above)
- [ ] **FR-WEB-07** (M) Authorised editors shall create, edit and publish pages and notices BLOCKED: website barrier
- [ ] **FR-WEB-09** (M) A verification page shall take a document number or QR code and show document type, number,… BLOCKED: website barrier (exception above)

*Should / Could items, after the Musts above:*

- [ ] **FR-WEB-08** (S) Show a faculty directory with name, department, designation, qualifications, specialisation and… BLOCKED: website barrier

