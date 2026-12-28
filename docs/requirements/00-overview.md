# UAS requirements: overview

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

## 1 Introduction

The University Automation System (UAS) is one web system that runs admission, student records, academics, examinations, results, fees, faculty data, administration and the public website of the university. It follows the academic model of Bangladeshi public universities: two semesters a year, a fixed curriculum, central semester-final examinations, departmental Examination Committees, and promotion and readmission rules. Section 15 lists the ordinances and official sources each rule rests on.

### 1.1 Purpose

This specification states what the UAS must do and how well it must do it, so that the system can be designed, built, tested and accepted against it. It is written for the university authorities, the development team and the testers.

### 1.2 Scope

| Module | Code | In scope | Covers |
|---|---|---|---|
| Admission | ADM | Yes | Circular, eligibility check, online application, fee payment, admit card, test result import, merit list, department allocation, migration rounds, admission closure |
| Student Management | STU | Yes | Student record, status, batch and section history, readmission, suspension, withdrawal, clearance, graduation |
| Academic Management | ACA | Yes | Curriculum and outcomes, academic calendar, batches, sections, offerings, registration, class routine, attendance |
| Examination & Results | EXM | Yes | Examination Committees, exam entry form, routine, seat plan, eligibility, admit card, marks, double examining, tabulation, results, promotion check, transcripts, certificates |
| Fees & Finance | FIN | Yes | Fee setup, dues, online and bank payments, receipts, student ledger, refunds, waivers, reports |
| Faculty & Staff | FAC | Yes | Teacher and staff profiles, course assignment, examination duties, faculty portal |
| Administration & Security | SEC | Yes | Users, roles, acting appointments, configuration, approvals, audit, notices, data import, backups |
| University Website | WEB | Yes | Public pages, department pages, notices, admission circular, result search, document verification, faculty directory |
| HR & Payroll | — | Later phase | Salary, leave, service records; faculty and staff keep an employee reference for linking |
| Library | — | Later phase | Catalogue and circulation; the library only gives a clearance in this phase |
| Residential halls | — | Later phase | Seat allotment and hall fees; the hall only gives a clearance in this phase |

Also outside this phase: conducting or marking the admission test, course materials and online submission (LMS), teacher evaluation, full university accounting, scholarships and stipends (tuition waivers are in scope), credit transfer from other universities, alumni services, and multiple campuses.

### 1.3 Definitions

| Term | Meaning |
|---|---|
| Batch | All students admitted to a department in one intake year, with the curriculum version in force at their admission |
| Section | A fixed group of up to 40 students of a batch |
| Semester | Half of an academic year: Semester 1 (January–June) or Semester 2 (July–December) |
| Year-semester | The position in the program, written “Year 2, Semester 1”; 8 in total |
| Offering | A course taught to one section of a batch in one semester |
| In-course assessment | Attendance, class tests, mid-semester test and assignments, marked by the course teacher |
| Semester-final examination | The central written or practical examination at the end of each semester |
| Examination Committee | The departmental body that sets questions, appoints examiners and tabulators, and recommends results for one batch and semester |
| Collegiate, non-collegiate, dis-collegiate | Attendance standing of a student in a semester (BR-11) |
| Retake | Re-sitting the semester-final examination of a course graded F |
| Improvement | Re-sitting the semester-final examination of a passed course graded C+ or lower, to raise the grade |
| Promotion | Moving from one academic year to the next after meeting the minimum CGPA (BR-23) |
| Readmission | Re-joining the same year-semester with the next batch (BR-24) |
| Special examination | A one-time examination for final-semester students who still have F grades (BR-21) |
| Clearance | Confirmation from an office that a student owes it nothing |
| Approval reference | The number, date and approver of a decision taken on paper and recorded in the UAS |

### 1.4 Notation

- IDs: BR business rule, A assumption, UR user requirement, SR system requirement, FR-XXX functional requirement of module XXX, NFR-XXX non-functional requirement of category XXX.
- Priority (MoSCoW): **M** Must, needed for the module to be accepted; **S** Should, delivered in the module’s release if time allows; **C** Could, may move to a later phase.
- “Shall” marks a mandatory statement. A value marked “configurable” is a parameter listed in Section 13 with its default.

## 2 University model

The university has four departments. Each runs one four-year bachelor (Honours) program of eight semesters and admits one batch every January. Classes, routines and examinations are scheduled by the university authorities, not chosen by students.

### 2.1 Departments and programs

| Code | Department | Program | Seats per intake | Sections |
|---|---|---|---|---|
| 01 | Computer Science and Engineering (CSE) | B.Sc. (Engg.) in CSE | 120 | 3 × 40 |
| 02 | Business Administration | Bachelor of Business Administration (BBA) | 120 | 3 × 40 |
| 03 | Civil Engineering | B.Sc. (Engg.) in Civil Engineering | 120 | 3 × 40 |
| 04 | English | B.A. (Honours) in English | 120 | 3 × 40 |

Seats and sections are configurable per intake. A new department or program is added as configuration, with no change to the software.

### 2.2 Academic year and semester

The academic year has two semesters: Semester 1 (January to June) and Semester 2 (July to December). There is no summer term. Each semester follows the 22-week pattern below; the Registrar sets the exact dates in the academic calendar.

| Part of semester | Weeks |
|---|---|
| Teaching and in-course assessment | 14 |
| Preparatory leave | 2 |
| Semester-final examinations | 4 |
| Semester break | 2 |

Results are due within 30 days of the last examination of the semester (BR-32).

### 2.3 Governance bodies

The UAS records the decisions of these bodies and offices; the decisions themselves are taken on paper (BR-41).

| Body or office | Role in the UAS |
|---|---|
| Syndicate | Confers degrees; approves fees; takes final disciplinary decisions |
| Academic Council | Approves curricula, ordinance parameters and degree recommendations |
| Registrar | Owns the academic calendar, student status, readmission and university records |
| Controller of Examinations | Schedules semester-final examinations, seat plans and admit cards; publishes results; issues transcripts and certificates |
| Department Chairman (Head) | Leads the department; chairs or proposes the Academic Committee and Examination Committee |
| Academic Committee (per department) | Recommends curriculum, course teachers, Examination Committee members and readmissions |
| Examination Committee (per department, batch and semester) | Moderates questions, appoints examiners and tabulators, recommends results (BR-30) |
| Admission Committee | Runs the admission cycle from circular to admission closure |
| Unfair Means Committee | Decides examination misconduct cases (BR-35) |
| Accounts office (Treasurer) | Fees, payments, ledgers, refunds |
| Library, residential hall offices | Give clearance before graduation and withdrawal |

## 3 Stakeholders and user classes

The UAS serves 19 user classes and three external services. One person may hold several roles, for example a teacher who is also an examiner and a tabulator. Department roles see only their own department.

| User class | Who | Main use of the UAS | Scope |
|---|---|---|---|
| Visitor | Anyone on the public website | Read university, program and admission information, notices; search admission results; verify documents | Public |
| Applicant | Person applying for admission | Check eligibility, apply, pay, download admit card, see result, choose departments, confirm admission | Own data |
| Student | Admitted student of any status | Registration, routine, attendance, exam entry form, admit card, results, dues, payments, requests | Own data |
| Teacher | Full-time, part-time or guest teacher | Class lists, attendance, in-course marks, examiner duties | Assigned offerings |
| Mentor | Teacher assigned to a section | Follow the section’s attendance, results and warnings | Assigned section |
| Department Chairman | Head of a department | Department oversight, approvals, Academic Committee and Examination Committee proposals | Own department |
| Department Coordinator | Department office staff | Offerings, routines, teacher assignment, readmission requests, department page | Own department |
| Examination Committee Chairman | Teacher chairing a committee | Appoint setters, examiners and tabulators; submit results | Own committee |
| Examination Committee Member | Internal or external member | Moderate questions; scrutiny | Own committee |
| Examiner | First, second or third examiner | Enter semester-final marks of assigned scripts | Assigned courses |
| Tabulator | Teacher appointed by a committee | Check tabulation sheets | Own committee |
| Controller of Examinations | Head of the examination office | Exam schedule, seat plans, admit cards, publication, corrections, certificates | University |
| Exam Office Staff | Staff of the Controller’s office | Prepare routines, seat plans, admit cards and documents | University; cannot publish |
| Registrar | Head of the registry | Calendar, status decisions, readmission, graduation, reports | University |
| Admission Committee | Committee and admission officers | Circular, eligibility rules, equivalence, merit list, allocation, closure | Admission |
| Accountant | Accounts office staff | Fee setup, bank payments, ledgers, refunds, waivers, reconciliation | University |
| Clearance Officer | Library, hall and office representatives | Give or refuse clearance | Own office |
| Website Editor | Authorized staff | Edit and publish website pages and notices | Assigned pages |
| System Administrator | IT office | Users, roles, configuration, backups, imports | Technical; sees no marks unless assigned |
| External services | Payment gateway and bank, email and SMS providers | Payment confirmation, messages | Interfaces only |

## 6 Student status lifecycle

A student record is created at admission closure as Active. It returns to Active after readmission or suspension, and it ends in Alumni or in one of three final statuses (BR-44).

```mermaid
stateDiagram-v2
    [*] --> Active: admission closure
    Active --> Graduated: requirements met (BR-25)
    Graduated --> Alumni: degree conferred
    Active --> AwaitingReadmission: fails promotion, dis-collegiate,\nmissed finals or unpaid dues
    AwaitingReadmission --> Active: readmitted with the next batch
    Active --> Suspended: expelled for a period
    Suspended --> AwaitingReadmission: end date (missed semesters)
    Suspended --> Active: end date (no semester missed)
    Active --> Withdrawn: own written request
    Active --> StudentshipCancelled: limits exceeded (BR-44)
    AwaitingReadmission --> StudentshipCancelled: readmission limit / 7-year limit
    Active --> Expelled: permanent expulsion
    Suspended --> Expelled: permanent expulsion
    AwaitingReadmission --> Withdrawn: own written request
    Suspended --> StudentshipCancelled: 7-year limit
```

Every transition is recorded with its effective date, reason, user and approval reference.

## 7 User requirements

User requirements state, in each user’s own terms, what they need to do with the UAS. Each one is realised by the functional requirements of the module named.

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-01 | Visitor | Read university, department, program and admission information and public notices | WEB |
| UR-02 | Visitor | Search an admission result with applicant ID and date of birth, and verify a transcript or certificate by its number or QR code | WEB |
| UR-03 | Applicant | Register with a verified mobile number or email, check eligibility, and apply to one or more admission units | ADM |
| UR-04 | Applicant | Pay the application fee online, get a receipt, and download the admit card | ADM, FIN |
| UR-05 | Applicant | See the test result and merit position, rank department choices, follow allocation rounds and stop migration | ADM |
| UR-06 | Applicant | Pay the admission fee, submit documents for verification, and see the admission confirmed | ADM, FIN |
| UR-07 | Student | See profile, registration, class routine, attendance and attendance standing | STU, ACA |
| UR-08 | Student | Confirm semester registration and pay the semester dues | ACA, FIN |
| UR-09 | Student | Submit the exam entry form, including retake and improvement courses, and download the admit card and seat | EXM |
| UR-10 | Student | See in-course marks, results, GPA, CGPA, backlog and promotion standing | EXM |
| UR-11 | Student | See the reason when registration or the admit card is blocked, and what clears it | ACA, EXM |
| UR-12 | Student | Pay dues online, download receipts and see the ledger | FIN |
| UR-13 | Student | Apply for readmission, re-scrutiny, transcript, certificate, ID card or withdrawal, and track each request | STU, EXM |
| UR-14 | Student | Update phone, address and photo | STU |
| UR-15 | Teacher | See assigned offerings, class lists and the personal routine | FAC |
| UR-16 | Teacher | Record attendance per class and enter in-course marks | ACA, EXM |
| UR-17 | Examiner | Enter semester-final marks of the assigned scripts without seeing the other examiner’s marks | EXM |
| UR-18 | Mentor | Follow the attendance, results and promotion standing of the assigned section | FAC |
| UR-19 | Department Coordinator | Generate and adjust offerings, assign teachers, prepare the class routine with clash warnings | ACA |
| UR-20 | Department Coordinator | Enter readmission, make-up test and excused-absence requests for approval | STU, ACA |
| UR-21 | Department Coordinator | Maintain the department’s page on the website | WEB |
| UR-22 | Department Chairman | See all students, attendance, results and dues of the department | STU, ACA |
| UR-23 | Department Chairman | Approve excused absences, make-up tests, curriculum equivalences and exceptions | ACA, EXM |
| UR-24 | Department Chairman | Propose the Examination Committee and the Academic Committee’s recommendations | EXM |
| UR-25 | Committee Chairman | Assign question setters, examiners and tabulators, follow mark submission, and submit the result | EXM |
| UR-26 | Tabulator | Check the computed tabulation sheet and raise queries | EXM |
| UR-27 | Controller | Create examination events, generate and adjust routines, seat plans and admit cards | EXM |
| UR-28 | Controller | Approve, publish and correct results; record unfair-means decisions; handle re-scrutiny | EXM |
| UR-29 | Controller | Issue grade sheets, transcripts, provisional and original certificates, and approve graduation lists | EXM, STU |
| UR-30 | Registrar | Set the academic calendar | ACA |
| UR-31 | Registrar | Decide readmission, suspension, withdrawal and cancellation, and record status changes | STU |
| UR-32 | Registrar | See university-wide dashboards and reports | SEC |
| UR-33 | Admission Committee | Publish circulars with units, seats, eligibility rules and dates | ADM |
| UR-34 | Admission Committee | Approve equivalences, import test marks, publish merit lists, run allocation rounds and close admission | ADM |
| UR-35 | Accountant | Configure fees, record bank deposits, reconcile online payments, process refunds and waivers | FIN |
| UR-36 | Accountant | See ledgers, dues lists and collection reports | FIN |
| UR-37 | Clearance Officer | Give or refuse clearance for a student, with a reason | STU |
| UR-38 | Website Editor | Create, edit and publish pages and notices after approval | WEB |
| UR-39 | System Administrator | Manage users, roles and acting appointments; configure parameters; run imports and backups; review audit logs | SEC |
| UR-40 | All users | Sign in securely, reset a password, receive notifications, and export the reports they are allowed to see | SEC |

## 14 Constraints, assumptions and release plan

### 14.1 Constraints and assumptions

| ID | Constraint or assumption |
|---|---|
| A-01 | The UAS is a web application that needs internet access and works on phones. There is no native app and no offline mode. |
| A-02 | The interface is in English. Names and addresses may be in Bangla and are stored as Unicode. |
| A-03 | Sizing: about 2,000 enrolled students (4 departments × 120 seats × 4 years, plus readmitted students), about 200 teachers and staff, and up to 30,000 applicants per intake. Normal load is 300 concurrent sessions; peak load is 2,000, on application deadline, result and exam entry deadline days. |
| A-04 | The admission test is held and marked outside the UAS; its marks are imported. |
| A-05 | Decisions of the Syndicate, Academic Council, committees and officers stay on paper. The UAS records their outcome under BR-41. |
| A-06 | The payment channels (a bank gateway and mobile financial services), the SMS provider and the hosting provider are chosen during development. Hosting is placed so that a student portal page loads in 3 seconds or less (95th percentile) on a 4 Mbps connection inside Bangladesh. |
| A-07 | Go-live is at the start of a semester (January or July), after the data of all running batches has been imported and reconciled (FR-SEC-14). |
| A-08 | The university’s legal office confirms that the UAS complies with Bangladesh data-protection law. |
| A-09 | The university has a bank booth on campus for fee deposits, and examination halls with fixed seat rows. |

### 14.2 Priorities

**Must** requirements are needed for a module to be accepted in its release. **Should** requirements are delivered in that release if time allows, or else in the release after it. **Could** requirements may move to a later phase.

### 14.3 Release plan

The UAS is delivered in four releases. Each release can be used on its own and is tested against the requirements it covers.

| Release | Content | Requirements |
|---|---|---|
| 1 Foundation | Users, roles, security, audit, configuration, approval records, academic calendar, departments, programs, curricula, batches, sections, rooms, faculty and staff, import of running batches | FR-SEC, FR-FAC-01 to 04, FR-ACA-01 to 07, FR-ACA-10 |
| 2 Academics and fees | Student records and statuses, registration, offerings, teacher assignment, routines, attendance and standing, dues, payments, ledger, receipts, reconciliation | FR-STU-01 to 06, FR-STU-15 to 17, FR-ACA-08 to 18, FR-FAC-05 to 11, FR-FIN |
| 3 Examinations and results | Committees, exam entry form, eligibility, admit cards, routines, seat plans, marks, double examining, tabulation, results, promotion, readmission, special examination, graduation, documents | FR-EXM, FR-STU-07 to 14, FR-STU-18 to 22, FR-ACA-19 |
| 4 Admission and website | Circular to admission closure, public website, result search, document verification | FR-ADM, FR-WEB |

The import of running batches (FR-SEC-14) follows the releases: students and curricula in Release 1, outstanding dues in Release 2, and results of every attempt in Release 3. Admission comes last because it runs once a year; any intake before Release 4 is admitted outside the UAS and imported.

## 15 References

The Basis column of Sections 4 and 5 uses these codes. Pages were consulted on 19 December 2026.

| Code | Source | Used for |
|---|---|---|
| KU-P | [Khulna University, Ordinance for Undergraduate Program (effective July 2022)](https://ku.ac.bd/discipline/uploads/courses/1769315114_Undergraduate%20Program%20Ordinance_01_01_2023.pdf) | Semester pattern, credit definition, credit load, registration windows, dues and registration, excused absence, absence from finals, maximum duration, pass grade, special term, graduation, distinction, outcome-based curriculum |
| KU-E | [Khulna University, Ordinance for Undergraduate Examination (effective July 2022)](https://ku.ac.bd/discipline/uploads/courses/1772955240_Ordinance%20for%20Undergraduate%20Examination_01_01_2023.pdf) | Examination Committee, conflict of interest, question setters, tabulators, 30-day result submission, continuous assessment, attendance marks, sessional rules, project and thesis examining, eligibility to sit, re-scrutiny |
| DU-S | [University of Dhaka, Department of Statistics, BS (Honours) Program](https://stat.du.ac.bd/wp-content/uploads/2020/10/BS-Hons.-Program.pdf) | Collegiate and non-collegiate standing, second and third examiners, promotion thresholds, readmission limit, improvement and retake limits, graduation CGPA |
| DU-FET | [University of Dhaka, Faculty of Engineering and Technology, academic rules](https://ssl.du.ac.bd/public/storage/pdf_manager/6a0c331666099.pdf) | Only D or higher counts as earned credit |
| RU-B | [University of Rajshahi, BBA Ordinance 2022–2023](https://www.ru.ac.bd/thm/wp-content/uploads/sites/134/2024/08/BBA-Ordinance-2022-2023_28_01_2024_280124_12.40-PM.pdf) | Third examiner at 20% or more, average of the two nearest marks, year-end viva voce |
| JnU | [Jagannath University, bachelor degree rules](https://jnu.ac.bd/portal/getdata/6009) | Promotion failure and readmission into Semester 1 of the same year |
| UGC | University Grants Commission of Bangladesh, uniform grading system | Grading scale |
| CUET | [CUET undergraduate admission eligibility](https://admissioncuet.ac.bd/eligibility-criteria) | Citizenship, subject-based eligibility, O/A Level requirements for engineering |
| DU admission | [Tutopiya, English-medium students and public universities in Bangladesh](https://www.tutopiya.com/blog/country-guides/english-medium-students-public-universities-bangladesh/) | Dhaka University’s O/A Level subject count, grade conversion and equivalence process |
| RU admission | [Jagonews24, University admission 2026–27: 16 universities relax GPA requirements (22 November 2026)](https://www.jagonews24.com/en/education/news/98662) | Combined and per-exam GPA minimums |
| DU automation | [Dhaka Tribune, DU launches automation software](https://www.dhakatribune.com/bangladesh/education/230601/du-launches-automation-software-to-connect) | Online exam forms, admit cards, results; provisional certificate and transcript within 5 working days |
| BAETE | [BAETE, Program Outcomes and Assessment](https://baetebangladesh.org/poa.php) | CO–PO mapping for accreditation of engineering programs |
| GST | Cluster admission system of the general, science and technology universities | Admission units, subject choice and migration rounds |
