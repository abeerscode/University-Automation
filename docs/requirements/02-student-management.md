# UAS requirements: Student Management (STU)

> Source of truth for the UAS. Claude must not edit files in `docs/requirements/` (blocked by a hook).
> If something here is unclear or contradictory, add it to `docs/questions.md` and continue with other work.
> Section numbers in the text refer to the full specification: Sections 4, 5 and 13 → `00-business-rules.md`; 8 and 10 → `nfr.md`; 11 → `docs/database/entities.md`; 12 → `reports-notifications.md`; the rest → `00-overview.md`.

**Module code:** STU  
**Release:** 2 Academics and fees (FR-STU-01 to 06, 15 to 17); 3 Examinations and results (the rest)  
**Business rules used most:** BR-02, BR-03, BR-04, BR-23, BR-24, BR-25, BR-26, BR-38, BR-41, BR-42, BR-44 (see `00-business-rules.md`)  
**Reports and notifications:** see `reports-notifications.md`  
**Cross-cutting requirements:** `nfr.md` (SR and NFR apply to every module)

## 9.2 Student Management (STU)

This module is the single source of truth about who a student is, which batch and section the student belongs to, and every status change since admission.

| ID | Functional requirement | Pri |
|---|---|---|
| FR-STU-01 | The system shall keep the student record: the application fields of Section 11.2, emergency contact, photo, signature, uploaded documents and ID card data. | M |
| FR-STU-02 | Every student shall have a permanent ID and roll (BR-04) that never change. The ID is the key in every record and document. | M |
| FR-STU-03 | The system shall manage the statuses of BR-44. Each change records effective date, reason, user and approval reference, and only the authorised role can make it. | M |
| FR-STU-04 | A student who is not Active shall get no registration, no new semester dues and no exam entry. Awaiting readmission and Suspended students stay visible in department lists, with their expected return semester. | M |
| FR-STU-05 | The system shall keep the admission batch, the current batch, the current section and every move, with dates and reasons. | M |
| FR-STU-06 | Only the Department Coordinator shall change a section, outside readmission placement, with the Chairman’s approval reference. The capacity rule of BR-03 applies. | M |
| FR-STU-07 | The system shall support readmission (BR-24). The Coordinator records the request with its cause, the Academic Committee’s recommendation and the Registrar’s approval. The system refuses a third readmission. It sets Awaiting readmission, cancels the student’s open registrations and unpaid dues of the semester being repeated, and marks the grades of the repeated semester or semesters Cancelled, keeping them in history. | M |
| FR-STU-08 | After each Semester 2 result, the system shall run the promotion check (BR-23) and list the students who fail it. Once the Registrar confirms, each listed student is readmitted under FR-STU-07, from Semester 1 of the same year. | M |
| FR-STU-09 | Students who are dis-collegiate (BR-11), or who did not sit a semester’s examinations because of dues or a missing exam entry form, shall be listed for readmission. So shall students with an approved medical case (BR-24). | M |
| FR-STU-10 | When the next batch reaches the year-semester to be repeated, the system shall place each awaiting student in a section of that batch (the one with fewest students, within BR-03 capacity), set Active, create the registration and dues, and attach the new batch’s curriculum version. Courses passed before the repeated semesters stay valid through the equivalence table (FR-ACA-04). | M |
| FR-STU-11 | When a Suspended student’s end date passes, the Registrar shall record the return. A student who missed semesters is placed as in FR-STU-10; otherwise the student returns to the same batch. | M |
| FR-STU-12 | A student shall apply online for withdrawal. The Registrar records it only after all clearances (FR-STU-19), then sets Withdrawn and closes open registrations. | M |
| FR-STU-13 | The system shall list for the Registrar each student who meets a cancellation cause of BR-44: readmission limit exceeded, 7-year limit reached, retake attempts exhausted with F remaining, or registration not completed by the last registration day. The Registrar records the decision: cancellation, or readmission where BR-24 allows it. | M |
| FR-STU-14 | The system shall warn the Chairman and the Registrar on 1 January of the seventh year of a student’s 7-year limit, and every month after that until the student graduates or leaves. | M |
| FR-STU-15 | The student portal shall show: profile, registration, routine, attendance and standing, exam entry form, admit card and seat, in-course marks, results, GPA, CGPA, backlog, promotion standing, dues, payments, requests and notices. | M |
| FR-STU-16 | Students shall edit only phone, address and photo. Other changes need a paper approval and are made by registry staff. | S |
| FR-STU-17 | The system shall list and search students by ID, name, department, batch, section, year-semester and status. | M |
| FR-STU-18 | Students shall request a transcript, testimonial, provisional or original certificate, duplicate certificate or ID card, track the request, and pay the related due. | M |
| FR-STU-19 | The system shall run a clearance request to each office of BR-38. Each Clearance Officer gives or refuses clearance with a reason; the accounts clearance is given automatically when no due is unpaid. | M |
| FR-STU-20 | The system shall run the graduation check (BR-25) after each final result, produce the graduation list for the Controller’s approval, set Graduated, and issue the provisional certificate and transcript within 5 working days of the final result. | M |
| FR-STU-21 | When the Syndicate’s conferment is recorded with its reference, the system shall set Alumni and allow the original certificate to be issued. | M |
| FR-STU-22 | The system shall produce ID card data and print files for new and replacement cards. | S |

## User requirements served

| ID | User | The user needs to… | Module |
|---|---|---|---|
| UR-07 | Student | See profile, registration, class routine, attendance and attendance standing | STU, ACA |
| UR-13 | Student | Apply for readmission, re-scrutiny, transcript, certificate, ID card or withdrawal, and track each request | STU, EXM |
| UR-14 | Student | Update phone, address and photo | STU |
| UR-20 | Department Coordinator | Enter readmission, make-up test and excused-absence requests for approval | STU, ACA |
| UR-22 | Department Chairman | See all students, attendance, results and dues of the department | STU, ACA |
| UR-29 | Controller | Issue grade sheets, transcripts, provisional and original certificates, and approve graduation lists | EXM, STU |
| UR-31 | Registrar | Decide readmission, suspension, withdrawal and cancellation, and record status changes | STU |
| UR-37 | Clearance Officer | Give or refuse clearance for a student, with a reason | STU |
