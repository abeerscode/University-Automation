# UAS requirements: Examination and Results (EXM)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** EXM  
**Release:** 3 Examinations and results  
**Business rules used most:** BR-13, BR-14, BR-15, BR-16, BR-17, BR-18, BR-19, BR-20, BR-21, BR-22, BR-23, BR-29, BR-30, BR-31, BR-32, BR-33, BR-34, BR-35, BR-36, BR-43 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.4 Examination and Results (EXM)

This module runs the central semester-final examinations, the work of the Examination Committees, and every result and academic document.

**Marks flow of one theory offering**

1. The course teacher enters attendance (from FR-ACA-15) and continuous-assessment marks.
2. The first and second examiners each enter semester-final marks for every script, without seeing each other’s marks.
3. A script whose two marks differ by 20% or more of the semester-final maximum goes to a third examiner (BR-31).
4. The system computes totals, grades and GPAs, and both tabulators check them independently.
5. The committee chairman submits the result; the Controller approves and publishes it, and it is locked.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-EXM-01 | Only the Controller shall create examination events (semester-final, special examination) inside the academic calendar. | M |
| FR-EXM-02 | The system shall record each Examination Committee (BR-30): department, batch, semester, chairman, internal and external members, and approval reference. It checks the rank rules, and records the replacement of any member with a conflict of interest. | M |
| FR-EXM-03 | The committee chairman shall assign, per course, 2 question setters, the first and second examiners and, for a two-teacher course, the examiners of Part A and Part B. The chairman also assigns the committee’s 2 tabulators. Each assignee sees only their duty. | M |
| FR-EXM-04 | In the window of the calendar, each registered student shall submit the exam entry form (BR-33). The form lists the regular courses and offers the student’s eligible retake, improvement and special-examination courses (FR-EXM-19). Submitting it creates the examination fee and per-course fees; late submission adds the late fine. | M |
| FR-EXM-05 | The system shall check eligibility for each student under BR-33 and issue the admit card (PDF) with photo, courses, dates and seats. A blocked student sees every reason and what clears it. | M |
| FR-EXM-06 | The system shall generate the semester-final routine from the registered courses and the examination period, with no two examinations of one batch and section on a day, and within room capacity. The Controller adjusts and publishes it; departments have read-only access. | M |
| FR-EXM-07 | The system shall detect each clash between a student’s regular and retake, improvement or special examinations. It lists the clashes for the Controller, who schedules the second paper on a make-up day; the make-up sitting appears on the admit card and seat plan. | M |
| FR-EXM-08 | The system shall generate seat plans from hall rows, columns and capacity, so that side-by-side seats hold different courses where possible, with retake and improvement students placed among the regular examinees. The Controller can adjust and print the plan, and each student sees their own seat. | M |
| FR-EXM-09 | The system shall print an attendance sheet per sitting and hall. The examination office records absentees; an absentee gets Absent (F) for that course (BR-17). | M |
| FR-EXM-10 | The Controller shall assign invigilators to each hall and sitting, and each teacher sees their duties. | S |
| FR-EXM-11 | The system shall store mark schemes per department and course type (BR-13 to BR-15), versioned, with components summing to 100. | M |
| FR-EXM-12 | The course teacher shall enter in-course marks per component, by screen or Excel import, with range and missing-value checks; the best-of rule of BR-13 is applied automatically. Test marks are visible to students once entered. A make-up test (BR-16) needs the Chairman’s approval before its mark can be entered. | M |
| FR-EXM-13 | Each examiner shall enter whole marks per script for their own part. On submission of both, the system compares the marks, assigns third-examiner cases to the person the chairman names, and computes the final mark by BR-31. All examiners’ marks are kept. | M |
| FR-EXM-14 | For project, thesis, internship and viva voce courses, the system shall take marks from the supervisor, second examiner, third examiner and board members as BR-15 requires, and compute the course mark. | M |
| FR-EXM-15 | The system shall compute totals, grades, grade points, GPA and CGPA, and produce the tabulation sheet. Each tabulator confirms it independently; a query returns the marks to the person who entered them. | M |
| FR-EXM-16 | The committee chairman shall submit the result to the Controller once both tabulators confirm. The system shows each committee’s days remaining against the 30-day limit (BR-32). The Controller approves and publishes at a time of their choosing; the result then shows in the student portal and is locked. | M |
| FR-EXM-17 | The system shall support the result statuses: Absent (F), Expelled (F), Withheld (no grade until released), Cancelled (repeated through readmission) and Incomplete (a project or thesis that runs over two semesters, graded at the end). | M |
| FR-EXM-18 | The system shall apply BR-18: a retake or improvement result replaces or competes with the earlier attempt, and the replaced attempt is marked (R) and left out of GPA and CGPA. | M |
| FR-EXM-19 | The system shall keep each student’s backlog (F courses, attempts used) and improvement eligibility (courses at C+ or lower, credits used against the 20-credit limit), and offer them in the exam entry form when the course is next examined. | M |
| FR-EXM-20 | After the Year 4, Semester 2 result, the system shall list students eligible for the special examination (BR-21), and the Controller schedules it with the same committee. | M |
| FR-EXM-21 | When a retake or improvement course has no equivalent in the current curriculum, the committee shall set a separate paper of the old course in the same examination event. | M |
| FR-EXM-22 | Only the Controller shall correct a published result, with a reason and an approval reference. A correction creates a new version, recomputes GPA, CGPA and promotion, and is audited. | M |
| FR-EXM-23 | Within 15 working days of publication, a student shall apply online for re-scrutiny of a theory course and pay the fee. The committee records the outcome; a change is published as a correction (FR-EXM-22). | S |
| FR-EXM-24 | The examination office shall record an unfair-means report, which sets the course result to Withheld. When the Unfair Means Committee’s decision is recorded with its reference, the system applies its effect under BR-35. | M |
| FR-EXM-25 | The system shall produce the semester grade sheet, tabulation sheet, result gazette per batch and semester, transcript, merit list and graduation list in PDF and Excel. Grade sheets and transcripts show (R) attempts. Each issued grade sheet, transcript and certificate carries a unique number and a QR code (FR-WEB-09). | M |
| FR-EXM-26 | The system shall store the grading scale per department, pre-filled with BR-18, and keep the grading and attendance scale versions used with each result. | M |
| FR-EXM-27 | The system shall compute merit positions under BR-26 for the graduation list. | S |
| FR-EXM-28 | A teacher shall map each mark component or final-exam question to course outcomes. After publication, the system computes CO attainment per offering: the share of students reaching 60% (configurable) of the marks mapped to each CO. | S |
| FR-EXM-29 | The system shall send the examination notifications of Section 12. | S |
| FR-EXM-30 | The system shall provide the examination reports of Section 12. | M |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-09 | Student | Submit the exam entry form, including retake and improvement courses, and download the admit card and seat | EXM |
| UR-10 | Student | See in-course marks, results, GPA, CGPA, backlog and promotion standing | EXM |
| UR-11 | Student | See the reason when registration or the admit card is blocked, and what clears it | ACA, EXM |
| UR-13 | Student | Apply for readmission, re-scrutiny, transcript, certificate, ID card or withdrawal, and track each request | STU, EXM |
| UR-16 | Teacher | Record attendance per class and enter in-course marks | ACA, EXM |
| UR-17 | Examiner | Enter semester-final marks of the assigned scripts without seeing the other examiner’s marks | EXM |
| UR-23 | Department Chairman | Approve excused absences, make-up tests, curriculum equivalences and exceptions | ACA, EXM |
| UR-24 | Department Chairman | Propose the Examination Committee and the Academic Committee’s recommendations | EXM |
| UR-25 | Committee Chairman | Assign question setters, examiners and tabulators, follow mark submission, and submit the result | EXM |
| UR-26 | Tabulator | Check the computed tabulation sheet and raise queries | EXM |
| UR-27 | Controller | Create examination events, generate and adjust routines, seat plans and admit cards | EXM |
| UR-28 | Controller | Approve, publish and correct results; record unfair-means decisions; handle re-scrutiny | EXM |
| UR-29 | Controller | Issue grade sheets, transcripts, provisional and original certificates, and approve graduation lists | EXM, STU |
