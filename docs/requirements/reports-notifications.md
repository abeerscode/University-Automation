# UAS requirements: reports and notifications

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

## 12 Reports and notifications

The UAS provides the 24 reports and 17 notification events below. Reports export to Excel and PDF for permitted roles (FR-SEC-12). Notifications go in-app and by email, and by SMS where enabled, without marks, grades or amounts (NFR-PRV-04).

### 12.1 Reports

| Module | Report | Main users |
|---|---|---|
| Admission | Applicants by unit, group, eligibility result and payment status | Admission Committee |
| Admission | Merit list, choices, allocation by round, migration and vacant seats | Admission Committee, Registrar |
| Admission | Admitted students by department and quota category | Admission Committee, Registrar |
| Student | Status changes, readmissions, suspensions, withdrawals, cancellations | Registrar, Chairman |
| Student | Promotion failures after each Semester 2 result | Registrar, Chairman |
| Student | 7-year limit watch list | Registrar, Chairman |
| Student | Clearance status and graduation list | Registrar, Controller |
| Academic | Section lists and course registration lists | Coordinator, teachers |
| Academic | Unregistered students after the last registration day | Registrar |
| Academic | Attendance by course and attendance standing (collegiate, non-collegiate, dis-collegiate) | Chairman, Controller, mentors |
| Academic | Class routine by section, teacher and room | Coordinator, teachers |
| Academic | PO attainment by batch | Chairman, quality assurance |
| Examination | Exam entry form and admit card status, with block reasons | Controller |
| Examination | Committee duties and mark submission status per offering | Committee chairman, Controller |
| Examination | Third-examiner cases | Committee chairman |
| Examination | Tabulation sheet and result gazette per batch and semester | Controller, department |
| Examination | Backlog, retake and improvement lists per course | Controller, Coordinator |
| Examination | Withheld, unfair-means and re-scrutiny cases | Controller |
| Examination | Result publication against the 30-day limit | Controller, Registrar |
| Finance | Collection by day, period, fee type and department | Accountant |
| Finance | Dues and defaulters by department, batch and section | Accountant, Chairman |
| Finance | Gateway reconciliation, mismatches, unconfirmed payments, refunds | Accountant |
| Finance | Waivers granted | Accountant, Registrar |
| University | Annual statistics: applicants, admissions, enrollment, results and graduates by department, batch and gender | Registrar |

### 12.2 Notification events

| Event | Recipients |
|---|---|
| Application submitted, paid, or found ineligible | Applicant |
| Equivalence approved or refused | Applicant |
| Admit card ready; test result published | Applicant |
| Allocated, migrated, or seat lost; admission fee deadline in 3 days | Applicant |
| Admission confirmed; student ID created | Applicant, student |
| Registration window open; registration confirmed or blocked by dues | Student |
| Attendance standing becomes non-collegiate or dis-collegiate | Student, mentor |
| Exam entry form window open; admit card ready or blocked, with reasons | Student |
| Routine or seat plan published or changed | Student, teacher |
| Duty assigned (setter, examiner, tabulator, invigilator) | Teacher |
| Marks returned with a query; third-examiner case assigned | Teacher, examiner |
| Result published or corrected | Student |
| Promotion failed; readmission placed | Student, Chairman |
| Due created; due date in 3 days; payment received; refund recorded | Student or applicant |
| Status changed; clearance given or refused | Student |
| 7-year limit warning | Chairman, Registrar |
| Acting appointment starts or ends | Acting user, System Administrator |
