# UAS requirements: Academic Management (ACA)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** ACA  
**Release:** 1 Foundation (FR-ACA-01 to 07, 10); 2 Academics and fees (08 to 18); 3 (19)  
**Business rules used most:** BR-01, BR-05, BR-06, BR-07, BR-08, BR-09, BR-10, BR-11, BR-12 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.3 Academic Management (ACA)

This module holds the curricula, the calendar, batches, offerings, registration, routines and attendance.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-ACA-01 | The system shall store each department and program: code, name, ID code (BR-04), seats, sections, credit load range (BR-06) and attendance thresholds (BR-11). | M |
| FR-ACA-02 | The system shall hold curriculum versions per program, each with its Academic Council approval reference. For every year-semester a version lists the courses with code, title, credits, type (BR-07), prerequisites and mark scheme. Each batch is linked to the version in force at its admission (BR-05). | M |
| FR-ACA-03 | Each curriculum version shall store the program educational objectives and program outcomes (POs). Each course in it stores its course outcomes (COs), each mapped to POs with a strength from 1 to 3. | S |
| FR-ACA-04 | For each pair of curriculum versions of a program, the Chairman shall approve an equivalence table mapping old courses to new ones, with a reference. Readmission, retake and improvement use it. A course with no equivalent is examined in its old form (FR-EXM-21). | M |
| FR-ACA-05 | The Registrar shall set the academic calendar per semester: teaching start and end, registration and late registration windows, last registration day, attendance lock date, exam entry form window and late window, preparatory leave, examination period, make-up days, result due date, fee due dates and holidays. | M |
| FR-ACA-06 | Each year the system shall create the new batch of every department, with the configured seats and sections, linked to the current curriculum version. | M |
| FR-ACA-07 | For each semester the system shall generate offerings for every section from the batch’s curriculum. Department staff may adjust them manually, and every change is logged. | M |
| FR-ACA-08 | The system shall run registration under BR-09. Opening the window creates provisional registrations and dues (SR-07). A registration is confirmed when no earlier due is overdue and the semester dues are paid. Late registration adds the late fine. | M |
| FR-ACA-09 | After the last registration day, the system shall list unregistered Active students for the Registrar (FR-STU-13), and create no attendance or exam entry for them. | M |
| FR-ACA-10 | The system shall keep a room master: name, building, type (classroom, laboratory, examination hall), capacity, and seat rows and columns for halls. Class routines and seat plans share it. | M |
| FR-ACA-11 | The department shall prepare the class routine (offering, teacher, room, day, time) within the configured class periods. The system warns about clashes of teacher, room and section across the whole university, and publishes the routine to students and teachers. | M |
| FR-ACA-12 | The assigned teacher shall record attendance for each class held: present, absent or late (BR-10). The teacher may mark a class cancelled or add a make-up class. Entries can be changed for 3 days; after that only the Chairman can change them, with a reason. Attendance locks on the date in the calendar. | M |
| FR-ACA-13 | The Coordinator shall record an excused absence with the medical certificate. The Chairman approves it, up to the BR-10 limit. | M |
| FR-ACA-14 | The system shall compute each student’s attendance per course and the semester average, and show the standing (BR-11) to the student, mentor and Chairman during the semester. At the attendance lock it fixes the standing, creates the non-collegiate fine due, and lists dis-collegiate students for readmission (FR-STU-09). | M |
| FR-ACA-15 | The system shall convert each course’s attendance to marks by the BR-12 scale and pass the value, with the scale version, to Examinations. | M |
| FR-ACA-16 | The system shall flag students whose prerequisite course is not passed, without blocking them (BR-08). | M |
| FR-ACA-17 | The system shall provide the academic reports of Section 12. | M |
| FR-ACA-18 | The system shall notify students and teachers of registration status, routine changes and attendance-standing changes. | S |
| FR-ACA-19 | From CO attainment (FR-EXM-28) and the CO–PO mapping, the system shall report PO attainment per batch, as evidence for accreditation and quality assurance. | S |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-07 | Student | See profile, registration, class routine, attendance and attendance standing | STU, ACA |
| UR-08 | Student | Confirm semester registration and pay the semester dues | ACA, FIN |
| UR-11 | Student | See the reason when registration or the admit card is blocked, and what clears it | ACA, EXM |
| UR-16 | Teacher | Record attendance per class and enter in-course marks | ACA, EXM |
| UR-19 | Department Coordinator | Generate and adjust offerings, assign teachers, prepare the class routine with clash warnings | ACA |
| UR-20 | Department Coordinator | Enter readmission, make-up test and excused-absence requests for approval | STU, ACA |
| UR-22 | Department Chairman | See all students, attendance, results and dues of the department | STU, ACA |
| UR-23 | Department Chairman | Approve excused absences, make-up tests, curriculum equivalences and exceptions | ACA, EXM |
| UR-30 | Registrar | Set the academic calendar | ACA |
