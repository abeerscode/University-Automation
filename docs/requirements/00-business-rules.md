# UAS requirements: business rules and parameters

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

## 4 Business rules: academic

These rules govern every academic function of the UAS. A functional requirement never overrides them. The Basis column names the source in Section 15; “University” marks a decision of this university.

### 4.1 Organisation, curriculum and credits

| ID | Rule | Basis |
|---|---|---|
| BR-01 | All departments run on one system. Department differences (curriculum, credits, course types, mark schemes, fees, thresholds, timing) are configuration, not separate code. | University |
| BR-02 | Each program has 4 academic years of 2 semesters (8 semesters), one intake each January and no summer term. A student must complete the degree within 7 academic years: by 31 December of the admission year + 6. Readmission and suspension time count toward the 7 years. | KU-P Art. 19 |
| BR-03 | Each department admits 120 students per intake (configurable) in 3 sections of 40, by roll ranges 1–40, 41–80 and 81–120. The section is the student’s home section until graduation. It changes only by readmission placement (BR-24) or a Chairman-approved exception, both recorded. A section may exceed its capacity by at most 5 (configurable). | University |
| BR-04 | Student ID = admission year (2 digits) + intake digit (1 = January) + department code (2 digits) + roll (3 digits), for example 25101001. Rolls are given in merit order at admission closure. The ID never changes, including after readmission. | University |
| BR-05 | Each batch follows one fixed curriculum version, approved by the Academic Council and in force at its admission. It names, for every year-semester, the courses with code, title, credits, type and prerequisites. Students do not choose courses. A new version applies only to batches admitted after it. Curricula are reviewed at least every 4 years. | KU-P Art. 10 |
| BR-06 | One credit = one 60-minute theory class or one 90-minute sessional class per week over the 14 teaching weeks. A semester carries 15 to 25 credits, and a program at least 140 credits. The exact totals are set in each curriculum. | KU-P Art. 6, 7 |
| BR-07 | Course types: theory, sessional (laboratory, studio, field work), project or thesis, internship, and viva voce. | KU-P, RU-B |
| BR-08 | Courses whose prerequisite is not passed are flagged to the student and the Chairman. Registration is not blocked, because the curriculum is fixed. | University |

### 4.2 Registration and attendance

| ID | Rule | Basis |
|---|---|---|
| BR-09 | Every student registers each semester for all courses of the batch’s year-semester; retake and improvement courses are entered on the exam entry form instead (BR-22). Registration is open for the first 5 working days of the semester. Late registration runs for the next 5 working days with a late fine. No registration is allowed after 15 working days. A student with overdue dues to the university cannot register. | KU-P Art. 12 |
| BR-10 | The course teacher records attendance for every class held. A teacher may mark a student late, which counts as present. A cancelled class is not counted as held; a make-up class is. With a medical certificate endorsed by the university medical officer, the Chairman may excuse up to 3 weeks of classes in a semester; excused classes are left out of the percentage. | KU-P Art. 13 |
| BR-11 | Attendance standing is decided per student per semester, on the average attendance across the semester’s theory and sessional courses. **Collegiate**, 75% or more: may sit the semester-final examination. **Non-collegiate**, 60% to below 75%: may sit after paying the non-collegiate fine. **Dis-collegiate**, below 60%: may not sit, and must take readmission (BR-24). The thresholds are configurable, but the collegiate threshold is never below 75%. | DU-S |
| BR-12 | Attendance marks are 10 per theory course: 90% or more = 10; 85% to below 90% = 9; 80–85% = 8; 75–80% = 7; 70–75% = 6; 65–70% = 5; 60–65% = 4; below 60% = 0. Other components of the same kind scale this table to their maximum. | KU-E Table 6 |

### 4.3 Assessment and marks

| ID | Rule | Basis |
|---|---|---|
| BR-13 | Theory course, 100 marks: attendance 10, continuous assessment 30, semester-final examination 60. Continuous assessment for a course of 3 or more credits is 4 class tests with the best 3 averaged; for a smaller course it is 3 tests with the best 2 averaged. A department may replace one test with a mid-semester test or an assignment. Test results are shown to students within 2 weeks. | KU-E Table 1, 2 |
| BR-14 | Sessional course, 100 marks by default: attendance 10, lab performance and reports 40, final lab test 30, viva voce 20 (configurable per department). Absence from the final lab test or the viva voce gives F in the course. | KU-E 2.2C; University default |
| BR-15 | Project or thesis: the supervisor and a second examiner each mark the work, and their average is used. A third examiner is appointed when they differ by 20% or more (BR-31). The defense or presentation is marked by a board of 3, whose average is used. Internship: supervisor report and presentation, under the department’s scheme. Viva voce course: marked by the Examination Committee at the end of each academic year, where the curriculum includes one. | KU-E 2.3; RU-B |
| BR-16 | A student who misses a class test or mid-semester test for illness, accident or bereavement may get one make-up per course, approved by the Chairman and held before the semester-final examination. Any other missed in-course assessment scores 0. | KU-E B.3; DU-S |
| BR-17 | A student absent from a semester-final examination gets F in that course. There is no make-up semester-final, except for a clash under BR-34. A student who misses all the semester-final examinations for illness may instead take readmission (BR-24), and then gets no F for that semester. | KU-P Art. 13 |

### 4.4 Grading and grade points

BR-18: total marks map to the UGC uniform grading scale. Each interval includes its lower bound and excludes its upper bound.

| Total marks | Letter grade | Grade point |
|---|---|---|
| 80 to 100 | A+ | 4.00 |
| 75 to below 80 | A | 3.75 |
| 70 to below 75 | A– | 3.50 |
| 65 to below 70 | B+ | 3.25 |
| 60 to below 65 | B | 3.00 |
| 55 to below 60 | B– | 2.75 |
| 50 to below 55 | C+ | 2.50 |
| 45 to below 50 | C | 2.25 |
| 40 to below 45 | D | 2.00 |
| below 40 | F | 0.00 |

| ID | Rule | Basis |
|---|---|---|
| BR-18 | Grading uses the scale above, stored per department and versioned. Total marks are kept to 2 decimals and the grade is read from the stored total, with no rounding to a whole number. Each examiner awards whole marks per script. The pass grade is D, and only courses graded D or above count as earned credits. GPA of a semester and CGPA = sum(grade point × credits) ÷ sum(credits), stored to 2 decimals and rounded half up. Each course counts once, at its latest valid attempt. An F counts as 0.00 until replaced. An attempt replaced by a retake or improvement is marked (R) and left out. | UGC; KU-E J.2; DU-FET; DU-S |

### 4.5 Retake, improvement and special examination

| ID | Rule | Basis |
|---|---|---|
| BR-19 | **Retake.** A student with F in a course sits that course’s semester-final examination again, with the next batch, when the course is next examined. The original in-course marks (attendance and continuous assessment) carry forward, and only the semester-final part is examined again; for a sessional course, the final lab test and viva voce are taken again. The new grade replaces the F. A course may be retaken at most twice, a special examination included; a student who still has F when both attempts are used cannot receive the degree (BR-44). | DU-S; KU-E B.8 |
| BR-20 | **Improvement.** A student with C+ or lower in a passed course may sit its semester-final examination once more, with the next batch, carrying forward the in-course marks. The better of the two grades counts. Improvement is limited to 20 credits over the program, and is not allowed once the final result of the degree is published. | DU-S |
| BR-21 | **Special examination.** After the Year 4, Semester 2 result, a student with F in at most 15 credits may sit a special examination of those courses. It is set by that semester’s Examination Committee and held within 3 months of the result (configurable). Each special-examination course counts as a retake attempt. | KU-P Art. 12.5.3; KU-E C.2.4 |
| BR-22 | Retake, improvement and special-examination courses are registered through the exam entry form (BR-33) and charged a fee per course (BR-37). They have no classes and no attendance standing. | University |

### 4.6 Promotion, readmission and graduation

| ID | Rule | Basis |
|---|---|---|
| BR-23 | **Promotion.** After the Semester 2 result of each year, a student is promoted to the next year if: Year 1 GPA ≥ 2.00; Year 2 CGPA ≥ 2.25; Year 3 CGPA ≥ 2.50 (configurable). Until that result is published, the student attends the next year’s Semester 1 provisionally. A student who fails promotion is readmitted with the next batch to Semester 1 of the same year (BR-24). | DU-S; JnU |
| BR-24 | **Readmission.** A student re-joins the same year-semester with the next batch when they: fail promotion (from Semester 1 of that year); are dis-collegiate; miss the semester-final examinations of a semester for illness (medical certificate within 8 working days after the last examination); do not complete registration in time, or cannot sit because of unpaid dues or no exam entry form; or return from suspension. A student may be readmitted at most twice in the program. Grades of the semester or semesters repeated are cancelled; earlier results stay. The student keeps the ID, pays the readmission fee, follows the new batch’s curriculum version (with its equivalence table), and the 7-year limit keeps running. | DU-S; JnU; KU-P Art. 12.4 |
| BR-25 | **Graduation.** A student qualifies for the degree when: all curriculum credits are earned with no F remaining; CGPA ≥ 2.50 (configurable); all results are published by the 7-year limit; and all offices have given clearance (BR-38). A CGPA of 3.75 or more earns *Degree with distinction*. A provisional certificate is issued once these conditions are met. The degree is conferred by the Syndicate on the recommendation of the Academic Council. | DU-S; KU-P Art. 18–20 |
| BR-26 | **Merit position.** Graduates of a batch who graduate with that batch, with no readmission, are ranked by CGPA, with ties broken by total marks over all courses. | University |

## 5 Business rules: admission, examinations, fees and records

### 5.1 Admission

| ID | Rule | Basis |
|---|---|---|
| BR-27 | **Eligibility.** Applicants must be Bangladeshi citizens. Each circular sets, per department: accepted HSC groups, minimum combined SSC + HSC GPA, minimum GPA in each exam, minimum subject grades, and accepted passing years. Dakhil counts as SSC and Alim as HSC. A Diploma is accepted only if the circular says so. O and A Level applicants need at least 5 O Level subjects, including Mathematics, and 2 A Level subjects. Their SSC-equivalent GPA is the average of the best 5 O Level grades, and the HSC-equivalent GPA the average of the best 2 A Level grades. Grades convert by A* = 5.00, A = 4.00, B = 3.50, C = 3.00; a D or below in a counted subject makes the applicant ineligible. The Admission Committee approves the equivalence of O/A Level and foreign results. | CUET; DU admission; RU admission; University |
| BR-28 | **Selection.** The admission test is held on paper outside the UAS; its marks are imported. An applicant applies to an admission unit, paying a fee for each unit. A unit covers one or more departments; by default Unit A (science group) covers CSE and Civil Engineering, Unit B (any group) BBA, and Unit C (any group) English. Each unit has one merit list by test marks; ties are broken by HSC GPA, then SSC GPA, then earlier application. Selected applicants rank the departments of the unit, and seats are allocated by merit and choice. Allocation runs in rounds: an admitted applicant moves up to a higher choice when a seat frees, unless they stop migration. Admission in one unit cancels the applicant’s selections in other units. Quota seats exist only where the circular declares them, with seat counts and supporting documents. No allocation happens after the admission closure date. | GST; University |

Default eligibility per department, replaced in each circular:

| Department | HSC group | Combined GPA | Minimum per exam | Subject condition |
|---|---|---|---|---|
| CSE | Science | 7.00 | 3.50 | HSC Physics, Chemistry and Higher Mathematics each ≥ 3.50 |
| Civil Engineering | Science | 7.00 | 3.50 | HSC Physics, Chemistry and Higher Mathematics each ≥ 3.50 |
| BBA | Any | 6.50 | 3.00 | None |
| English | Any | 6.50 | 3.00 | HSC English ≥ 3.50 |

The combined and per-exam GPAs follow Rajshahi University’s 2026–27 requirements. The subject conditions are university defaults.

### 5.2 Examination conduct and results

| ID | Rule | Basis |
|---|---|---|
| BR-29 | Semester-final examinations are central. The Controller schedules them within the examination period of the calendar, with no two examinations of the same batch and section on one day. Departments see routines and seat plans read-only. A student enters the hall only with the admit card and the university ID card. | DU-S; KU-E K.2 |
| BR-30 | **Examination Committee.** Each department forms a committee for every batch and semester, on the Academic Committee’s recommendation, recorded with an approval reference. It has a chairman (the Chairman, or a teacher of at least Associate Professor rank), 3 internal members (at least Assistant Professor; lecturers if needed), and 1 external member from outside the department or university (at least Associate Professor). A member who is a close relative of an examinee is replaced. The committee moderates questions, appoints question setters, examiners and tabulators, scrutinises scripts and recommends results. The Year 4, Semester 2 committee also conducts the special examination. | KU-E C.1, C.2 |
| BR-31 | **Double examining.** Each theory course has 2 question setters, one preferably the course teacher. Every semester-final script is marked by 2 examiners: the course teacher first, and a second examiner from the department, another department or another university. The final mark is their average. When the two marks differ by 20% or more of the semester-final maximum, a third examiner marks the script; the third examiner is appointed from the panel and is not a committee member or tabulator. The final mark is then the average of the two nearest marks, or of all three if the third lies exactly midway. When a course has two teachers, the paper has Part A and Part B, each set and examined separately. | RU-B; DU-S; KU-E D, I |
| BR-32 | **Results.** Two tabulators prepare and cross-check the tabulation of each committee independently. The committee chairman submits the result to the Controller within 30 days of the last examination. The Controller publishes it, and published results are locked. Only the Controller can correct a published result, with a reason and an approval reference; a correction creates a new version. | KU-E 3, 4 |
| BR-33 | **Exam entry form and eligibility.** Before each semester-final examination, a student submits an exam entry form in the calendar window. It lists the regular courses and any retake, improvement or special-examination courses, and charges the examination fee. The admit card is issued only when the student: is registered for the semester, or has only retake courses left after Year 4; has submitted the form; has no overdue dues; is collegiate, or non-collegiate with the fine paid; and is not barred by a disciplinary decision. | KU-E K.1; DU-S |
| BR-34 | **Clashes.** When a student’s regular examination and a retake, improvement or special examination fall at the same time, the UAS detects the clash. The Controller schedules the second paper on a make-up day after the examination period. | University |
| BR-35 | **Unfair means.** A reported case withholds the student’s result for that examination until the Unfair Means Committee decides. The decision is recorded with its reference and has one effect: the course examination cancelled (F); all examinations of that semester cancelled (readmission, BR-24); expulsion for a period (status Suspended); or permanent expulsion (status Expelled). | KU-E J.4; University |
| BR-36 | **Re-scrutiny.** Within 15 working days of publication, a student may apply for re-scrutiny of a theory course on payment of the re-scrutiny fee. Re-scrutiny checks totals and unmarked answers; students do not see their scripts. A changed mark is published as a correction (BR-32). | KU-E 5 |

### 5.3 Fees and clearance

| ID | Rule | Basis |
|---|---|---|
| BR-37 | Fees are fixed amounts approved by the Syndicate and configured per department: application fee per unit; admission fee; semester fee; examination fee per semester (may differ by course type); retake, improvement and special-examination fee per course; non-collegiate fine; readmission fee; late fine; re-scrutiny fee per course; and transcript, certificate, duplicate-certificate and ID card fees. | University |
| BR-38 | Before a provisional certificate or a withdrawal, the student needs clearance from the accounts office, library, residential hall, department and examination office (configurable list). | University |
| BR-39 | Each due is paid in full, online or by deposit at the university’s bank booth; offices take no cash. A due is overdue from the day after its due date. A late fine is charged once per late action, never per day. | DU automation; University |
| BR-40 | A refund is made only by the Accountant, on an approval reference, through a reversing entry. A full or half free-studentship reduces the student’s semester fee for one semester, on an approval reference. | University |

### 5.4 Status and records

| ID | Rule | Basis |
|---|---|---|
| BR-41 | Decisions taken on paper are recorded with reference number (format DEPT-TYPE-YYYY-NNNN), approver, date and type, with an optional scanned copy. An error is corrected by a new record that refers to the old one. | University |
| BR-42 | Academic and financial history is never deleted. A correction adds a new version or a reversing entry that refers to the original. | University |
| BR-43 | Separation of duties: no user approves their own entry or request. An examiner cannot see the other examiner’s marks before submitting, and cannot tabulate, verify or approve a course they examined. | KU-E C.1.4; University |
| BR-44 | **Student statuses.** *Active*: registered or eligible to register, including a student who has finished all eight semesters and has only retake courses left. *Awaiting readmission*: not enrolled until the next batch reaches the year-semester to be repeated. *Suspended*: expelled for a period; no enrollment until the end date. *Withdrawn*: left at the student’s own written request. *Studentship cancelled*: readmission limit exceeded, 7-year limit reached, retake attempts exhausted, or registration not completed with readmission refused. *Expelled*: permanent expulsion. *Graduated*: degree requirements met and provisional certificate issued. *Alumni*: degree conferred by the Syndicate. Only the Registrar (or the Controller for Graduated) changes a status, always with an approval reference. | DU-S; KU-P; University |

## 13 Configuration parameters

Every value the university may change without new software is a versioned parameter (SR-03). The table gives each default and the role that changes it, on the authority of the approving body.

| Parameter | Default | Changed by | Rule |
|---|---|---|---|
| Seats per department per intake | 120 | Admission Committee | BR-03 |
| Section size; overflow tolerance | 40; 5 | Registrar | BR-03 |
| Maximum duration | 7 academic years | Registrar (Academic Council) | BR-02 |
| Credits per semester; minimum program credits | 15–25; 140 | Chairman (Academic Council) | BR-06 |
| Registration, late registration, last registration day | 5; next 5; 15 working days | Registrar | BR-09 |
| Excused absence limit | 3 weeks per semester | Registrar | BR-10 |
| Collegiate and dis-collegiate thresholds | 75%; 60% | Chairman (minimum 75%) | BR-11 |
| Attendance marks scale | 10 / 9 / 8 / 7 / 6 / 5 / 4 / 0 by 5-point bands | Chairman | BR-12 |
| Theory mark scheme | 10 + 30 + 60 | Chairman | BR-13 |
| Class tests counted | best 3 of 4; best 2 of 3 | Chairman | BR-13 |
| Sessional mark scheme | 10 + 40 + 30 + 20 | Chairman | BR-14 |
| Grading scale | UGC uniform scale | Controller | BR-18 |
| Retake attempts per course | 2 | Registrar | BR-19 |
| Improvement grade limit; credit limit | C+ or lower; 20 credits | Registrar | BR-20 |
| Special examination credit limit; window | 15 credits; 3 months | Controller | BR-21 |
| Promotion thresholds | GPA 2.00; CGPA 2.25; CGPA 2.50 | Registrar (Academic Council) | BR-23 |
| Readmissions allowed | 2 | Registrar | BR-24 |
| Medical case deadline | 8 working days after last examination | Registrar | BR-24 |
| Graduation CGPA; distinction CGPA | 2.50; 3.75 | Registrar (Academic Council) | BR-25 |
| Eligibility rules and admission units | Section 5.1 table | Admission Committee | BR-27, BR-28 |
| Third-examiner trigger | 20% of the semester-final maximum | Controller | BR-31 |
| Tabulators per committee | 2 | Controller | BR-32 |
| Result submission limit | 30 days after last examination | Controller | BR-32 |
| Make-up days after examination period | 2 to 3 | Controller | BR-34 |
| Re-scrutiny window | 15 working days | Controller | BR-36 |
| Fee types and amounts | Set by Syndicate | Accountant | BR-37 |
| Clearance offices | Accounts, library, hall, department, examination office | Registrar | BR-38 |
| Guest account expiry | 30 days after last result | System Administrator | FR-FAC-02 |
| CO attainment target | 60% | Chairman | FR-EXM-28 |
| Session timeout; lockout | 30 minutes; 5 failures, 15 minutes | System Administrator | FR-SEC-01 |
| Applicant data retention | 2 years | Registrar | NFR-PRV-03 |
