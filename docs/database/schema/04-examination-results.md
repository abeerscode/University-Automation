# Schema: Examination and Results (EXM1)

- Status: Approved on 2026-12-30; built by the migration `EXM1_ExaminationResults`
- Requirements covered: FR-EXM-01 to FR-EXM-30, FR-WEB-09 (the issued documents); BR-13 to BR-22, BR-26, BR-29 to BR-36, BR-41
  to BR-43; the results of FR-SEC-14 (IMPORT-3)
- Depends on approved keys: SEC1, SEC1a, ACA1, FAC1, STU1
- **Needs before its migration:** FAC2 (the teachers of an offering), ACA2 (registrations, attendance, `aca.AttendanceScale`) and
  FIN1 (`fin.Due`). ACA2 and FIN1 are designed and wait for approval; the two names are those that this design expects. If they get another
  name, only the foreign keys marked "ACA2" and "FIN1" below change
- Size: 36 new tables in `exm`. The three tables of the mark schemes exist already (ACA1). One existing table changes: `aca.CalendarEvent` gets two event
  types (see "The calendar")

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as defined
  in `07-administration-security.md`. Every table below is audited, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`. No row of this module is ever deleted (BR-42).
- **A person** in a duty or committee is a teacher of this university or an external examiner: `FacultyId` and
  `ExternalExaminerId`, of which exactly one is set (FAC1). "The person check" below means the check constraint for that.
- **Ended, not deleted.** A duty or membership that somebody gives up gets `EndedAt` and `EndReason`; the successor is a new row.
- "The Facade" is the business layer: it checks what one row cannot show.
- **Two people at once (SR-12).** A change of a child row also writes its parent (committee, event, entry form or result sheet), so
  that the `RowVersion` of the parent finds a second person who changes the same thing.

## How the tables follow the work

1. The Controller creates an event (`ExamEvent`). The department's committee (`ExamCommittee`) examines its courses (`ExamCourse`).
2. Each student submits a form (`ExamEntryForm`) with one line per course (`ExamEntryCourse`). **This line is the attempt**: the seat, the
   marks of the examiners and the result all refer to it.
3. In-course marks are entered during the semester, before there is a form. They therefore refer to the offering and the student.
4. The committee's results of one event are one `ResultSheet`: computed, checked by two tabulators, submitted, published.
5. A published result is a `CourseResult`. A change is always a new version of it.

## Tables: grading scale

### exm.GradingScale

Purpose: the versions of the grading scale of a department. Requirements: FR-EXM-26, BR-18, SR-03, Section 13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DepartmentId | int | No | FK | aca.Department.Id | |
| VersionNo | int | No | | | 1, 2, 3 ... per department |
| EffectiveFrom | date | No | | | 1 January or 1 July: a change applies from the next semester |
| SupersedesId | int | Yes | FK | exm.GradingScale.Id | a version with the same `EffectiveFrom` that this one replaces before it takes effect |
| IsCurrent | bit | No | | | 0 once replaced in that way. Denormalized: needed for the filtered unique index (SR-03, versioning pattern) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | the paper decision, where there is one |
| Reason | nvarchar(500) | Yes | | | required after version 1; the Facade checks this |

Indexes: `UX_GradingScale_DepartmentId_VersionNo` (unique), `UX_GradingScale_DepartmentId_EffectiveFrom` (unique, where
`IsCurrent = 1`), `UX_GradingScale_SupersedesId` (unique, where not null), `IX_GradingScale_ApprovalRecordId`.
Check constraints: `CK_GradingScale_VersionNo`: `>= 1`; `CK_GradingScale_EffectiveFrom`: the day is 1 and the month is 1 or 7.
Seed data: version 1 for each of the four departments, effective from 2000-01-01, so that it also covers imported results.

### exm.GradingScaleGrade

Purpose: one line of a scale. Requirements: FR-EXM-26, BR-18. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| GradingScaleId | int | No | FK | exm.GradingScale.Id | |
| LetterGrade | nvarchar(5) | No | | | A+, A, A-, B+, B, B-, C+, C, D, F |
| GradePoint | decimal(3,2) | No | | | |
| LowerBound | decimal(5,2) | No | | | included; the interval ends below the next higher bound, so no upper bound is stored |

Indexes: `UX_GradingScaleGrade_GradingScaleId_LetterGrade`, `UX_GradingScaleGrade_GradingScaleId_LowerBound` (both unique).
Check constraints: `CK_GradingScaleGrade_GradePoint`: `BETWEEN 0 AND 4`; `CK_GradingScaleGrade_LowerBound`: `>= 0 AND < 100`.
Seed data: the ten lines of BR-18 for each of the four scales (40 rows).

The Facade checks that one line starts at 0, that this line has 0.00 points, and that a higher bound has more points. A saved
version never changes.

## Tables: events and committees

### exm.ExamEvent

Purpose: a semester-final or special examination. Requirements: FR-EXM-01, FR-EXM-06, FR-EXM-08, FR-EXM-20, BR-21, BR-29. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | for a special examination: the Year 4, Semester 2 term whose results it follows |
| EventType | nvarchar(30) | No | | | SemesterFinal, Special |
| Name | nvarchar(200) | No | UX | | for example "Semester final, July to December 2026" |
| RoutinePublishedAt | datetimeoffset(0) | Yes | | | null: the routine is a draft that only the examination office sees |
| SeatPlanPublishedAt | datetimeoffset(0) | Yes | | | the same for the seat plan |
| CancelledAt | datetimeoffset(0) | Yes | | | an event created by mistake; only while nobody has submitted a form |
| CancellationReason | nvarchar(500) | Yes | | | |

Indexes: `UX_ExamEvent_Name` (unique, where `CancelledAt IS NULL`), `UX_ExamEvent_AcademicTermId_EventType` (unique, where
`CancelledAt IS NULL`), `IX_ExamEvent_AcademicTermId`.
Check constraints: `CK_ExamEvent_EventType`; `CK_ExamEvent_Cancelled`: `CancelledAt` and
`CancellationReason` are both null or both set.
Seed data: none.

**The calendar** (SR-05, ACA1). An event stores no dates: they are in `aca.CalendarEvent`, for a special examination under two new event types, `SpecialExamEntryForm` and
`SpecialExamination`, in the Year 4, Semester 2 term. The migration of EXM1 adds the two to `CK_CalendarEvent_EventType`. Like ResultDue they may lie in the next semester, and the calendar can be published without them.
The calendar must be published before an event is created. The Facade checks the three months of a special examination (`EXM.SpecialExamWindowMonths`) from the publication of the result.

### exm.ExamCommittee

Purpose: the Examination Committee of a batch in a semester. Requirements: FR-EXM-02, FR-EXM-16, BR-30. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| BatchId | int | No | FK | aca.Batch.Id | the department follows from it |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | the year and semester of the batch follow from the two |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | type COMM, recommended by the Academic Committee of the department |

Indexes: `UX_ExamCommittee_BatchId_AcademicTermId` (unique), `IX_ExamCommittee_AcademicTermId`, `IX_ExamCommittee_ApprovalRecordId`.
Check constraints: none.
Seed data: none.

The committee of Year 4, Semester 2 also holds the special examination, so it needs no second row (BR-30).

### exm.ExamCommitteeMember

Purpose: who belongs to a committee, in which seat, from when to when. Requirements: FR-EXM-02, BR-30, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamCommitteeId | int | No | FK | exm.ExamCommittee.Id | |
| MemberRole | nvarchar(30) | No | | | Chairman, Internal, External |
| FacultyId | int | Yes | FK | fac.Faculty.Id | a teacher of this university; also an external member from another department |
| ExternalExaminerId | int | Yes | FK | fac.ExternalExaminer.Id | a member from another university; only for External |
| Designation | nvarchar(30) | No | | | Denormalized: the rank when appointed, because the rank rules hold for that day (BR-30, FAC1) |
| Affiliation | nvarchar(200) | No | | | Denormalized: the department or university when appointed, for the same reason |
| ReplacesId | int | Yes | FK | exm.ExamCommitteeMember.Id | the member whose seat this one took |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | required for a replacement: the decision that names the new member. The first members have the approval of the committee |
| AppointedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current |
| EndCause | nvarchar(30) | Yes | | | ConflictOfInterest, Unavailable, EnteredByMistake |
| EndReason | nvarchar(500) | Yes | | | |

Indexes: `UX_ExamCommitteeMember_Chairman` (unique on ExamCommitteeId, where `MemberRole = 'Chairman' AND EndedAt IS NULL`),
`UX_ExamCommitteeMember_External` (unique on ExamCommitteeId, where `MemberRole = 'External' AND EndedAt IS NULL`),
`UX_ExamCommitteeMember_Faculty` (unique on ExamCommitteeId, FacultyId, where `FacultyId IS NOT NULL AND EndedAt IS NULL`),
`UX_ExamCommitteeMember_ReplacesId` (unique, where not null), `IX_ExamCommitteeMember_ExamCommitteeId`,
`IX_ExamCommitteeMember_FacultyId_EndedAt`, `IX_ExamCommitteeMember_ExternalExaminerId_EndedAt`, `IX_ExamCommitteeMember_ApprovalRecordId`.
Check constraints: `CK_ExamCommitteeMember_MemberRole`; `CK_ExamCommitteeMember_EndCause`; `CK_ExamCommitteeMember_Designation`: the values of
`fac.Faculty`; `CK_ExamCommitteeMember_Person`: the person check, and an `ExternalExaminerId` only for External;
`CK_ExamCommitteeMember_Ended`: `EndedAt`, `EndCause` and `EndReason` are all null or all set, and `EndedAt >= AppointedAt`;
`CK_ExamCommitteeMember_Replaces`: `ReplacesId IS NULL OR ApprovalRecordId IS NOT NULL`.
Seed data: none.

The Facade checks the ranks and that a complete committee has 3 internal members. It accepts lecturers only with a note in the reason of
the approval. A close relative of an examinee is reported by a person; the system cannot find this itself.

### exm.ExamCourse

Purpose: a course that a committee examines in an event. Requirements: FR-EXM-03, FR-EXM-06, FR-EXM-14, FR-EXM-21, BR-22, BR-31. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEventId | int | No | FK | exm.ExamEvent.Id | |
| ExamCommitteeId | int | No | FK | exm.ExamCommittee.Id | of the semester of the event; the Facade checks this |
| CurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | |
| MarkSchemeVersionId | int | No | FK | exm.MarkSchemeVersion.Id | the maximum of the parts that are examined here. The same as that of the offerings, or for an old course the version of the first attempts |
| IsSeparatePaper | bit | No | | | default 0; 1: an old course without an equivalent, which only retake and improvement students sit (FR-EXM-21) |
| HasTwoParts | bit | No | | | default 0; 1: Part A and Part B are set and examined apart (BR-31) |
| CancelledAt | datetimeoffset(0) | Yes | | | added by mistake; only while no student has entered for it |

Indexes: `UX_ExamCourse_ExamEventId_CurriculumCourseId` (unique, where `CancelledAt IS NULL`), `UX_ExamCourse_Id_ExamEventId` (unique constraint;
the sittings refer to it), `IX_ExamCourse_ExamEventId`, `IX_ExamCourse_ExamCommitteeId`, `IX_ExamCourse_CurriculumCourseId`, `IX_ExamCourse_MarkSchemeVersionId`.
Check constraints: none.
Seed data: none.

The event creates a row for every course with an active offering in the semester. Rows for the old courses are added when the backlog shows
students for them. Courses that are not written (sessional, project, internship, viva voce) also have a row, without a sitting.

### exm.ExamDuty

Purpose: who sets, examines or tabulates, from when to when. Requirements: FR-EXM-03, FR-EXM-13 to FR-EXM-15, BR-15, BR-30 to BR-32, BR-43, FR-FAC-11. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamCommitteeId | int | No | FK | exm.ExamCommittee.Id | whose chairman assigns the duty |
| ExamCourseId | int | Yes | FK | exm.ExamCourse.Id | null only for a tabulator, who works for the whole committee |
| DutyType | nvarchar(30) | No | | | QuestionSetter, FirstExaminer, SecondExaminer, ThirdExaminer, VivaExaminer, Tabulator |
| PaperPart | nvarchar(1) | Yes | | | A or B, for a paper with two parts |
| SectionId | int | Yes | FK | aca.Section.Id | the scripts of one section; null: the scripts of all sections. Only for examiners |
| FacultyId | int | Yes | FK | fac.Faculty.Id | |
| ExternalExaminerId | int | Yes | FK | fac.ExternalExaminer.Id | |
| AssignedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current |
| EndReason | nvarchar(500) | Yes | | | |

Indexes: `UX_ExamDuty_Examiner` (unique on ExamCourseId, DutyType, PaperPart, SectionId, where `EndedAt IS NULL AND DutyType IN ('FirstExaminer',
'SecondExaminer')`): one examiner per part and section; `UX_ExamDuty_Faculty` (unique on ExamCommitteeId, ExamCourseId, DutyType, PaperPart, SectionId,
FacultyId, where `EndedAt IS NULL AND FacultyId IS NOT NULL`), `UX_ExamDuty_External` (the same with ExternalExaminerId);
`IX_ExamDuty_ExamCommitteeId_DutyType`, `IX_ExamDuty_ExamCourseId`, `IX_ExamDuty_SectionId`, `IX_ExamDuty_FacultyId_EndedAt`,
`IX_ExamDuty_ExternalExaminerId_EndedAt` (the duties of a person). SQL Server treats two nulls in a unique index as equal, so the indexes also
hold without a part or section.
Check constraints: `CK_ExamDuty_DutyType`; `CK_ExamDuty_Person`: the person check; `CK_ExamDuty_Course`: `ExamCourseId` is null exactly when the duty is
Tabulator; `CK_ExamDuty_PaperPart`: null, or A or B for a setter or an examiner of a script; `CK_ExamDuty_Section`: `SectionId IS NULL OR DutyType IN ('FirstExaminer',
'SecondExaminer')`; `CK_ExamDuty_Ended`: `EndedAt` and `EndReason` are both null or both set, and `EndedAt >= AssignedAt`.
Seed data: none.

Rules that the Facade keeps, because they span several rows:

- A theory course has 2 setters. The page proposes the teachers of the offerings and of Part A and Part B (FAC2) as setters and first examiners.
  Different sections may have different first examiners, because each course teacher marks first (BR-31).
- First, second and third examiner of a script are three different persons. A third examiner is no member or tabulator of the committee.
- A committee has as many tabulators as `EXM.TabulatorsPerCommittee` says. A tabulator has no course of this committee as an examiner, and nobody who
  examined a course verifies or approves its result (BR-43).
- The duty opens only this duty (SR-04): an examiner sees the student IDs and marks of the own scripts, and a setter sees only the course.

## Tables: entry form and admit card

### exm.ExamEntryForm

Purpose: the exam entry form of a student for an event. Requirements: FR-EXM-04, FR-EXM-05, BR-22, BR-33, BR-37. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEventId | int | No | FK | exm.ExamEvent.Id | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| SubmittedAt | datetimeoffset(0) | No | | | |
| IsLate | bit | No | | | in the late window. Denormalized: the calendar as it was on that day decided the late fine (BR-39) |
| ExamFeeDueId | int | Yes | FK | fin.Due.Id | FIN1. Null for a student with only retake courses left, or for a special examination |
| LateFineDueId | int | Yes | FK | fin.Due.Id | FIN1. Set when late |
| CancelledAt | datetimeoffset(0) | Yes | | | a readmission or withdrawal closes the form |
| CancellationReason | nvarchar(500) | Yes | | | |

Indexes: `UX_ExamEntryForm_ExamEventId_StudentId` (unique, where `CancelledAt IS NULL`), `UX_ExamEntryForm_Id_ExamEventId` (unique constraint; the
courses refer to it), `IX_ExamEntryForm_ExamEventId`, `IX_ExamEntryForm_StudentId`, `IX_ExamEntryForm_ExamFeeDueId`, `IX_ExamEntryForm_LateFineDueId`.
Check constraints: `CK_ExamEntryForm_LateFine`: `LateFineDueId IS NULL OR IsLate = 1`; `CK_ExamEntryForm_Cancelled`: `CancelledAt` and `CancellationReason` are both
null or both set.
Seed data: none.

### exm.ExamEntryCourse

Purpose: one attempt of a student at a course. Requirements: FR-EXM-04, FR-EXM-07, FR-EXM-09, FR-EXM-19 to FR-EXM-21, BR-17, BR-19 to BR-22, BR-34. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryFormId | int | No | FK | exm.ExamEntryForm | composite key with ExamEventId |
| ExamEventId | int | No | FK | exm.ExamEntryForm, exm.ExamCourse | Denormalized: part of both composite keys, so that a form lists only courses of its own event |
| ExamCourseId | int | No | FK | exm.ExamCourse | composite key with ExamEventId. The course as it is examined now; for a retake it may be the equivalent one |
| EntryType | nvarchar(30) | No | IX | | Regular, Retake, Improvement, Special |
| OfferingId | int | Yes | FK | aca.Offering.Id | for Regular: whose in-course marks count |
| EarlierResultId | int | Yes | FK | exm.CourseResult.Id | for the other types: the result to replace or improve, whose in-course marks carry forward (BR-19, BR-20) |
| MarkingSectionId | int | Yes | FK | aca.Section.Id | whose examiners mark the script: the own section, or for the others the one that the system chooses |
| CourseFeeDueId | int | Yes | FK | fin.Due.Id | FIN1. The fee per retake, improvement or special-examination course (BR-37) |
| MakeUpSittingId | int | Yes | FK | exm.ExamSitting | composite key with ExamCourseId, so it is a sitting of this course. Set when a clash moves this paper to a make-up day (BR-34); null: the ordinary sitting of the course |
| IsAbsent | bit | Yes | | | null until the attendance sheet is recorded; 1 gives F (BR-17) |
| AbsenceRecordedAt | datetimeoffset(0) | Yes | | | |
| RemovedAt | datetimeoffset(0) | Yes | | | taken off the form before the window closed |

Indexes: `UX_ExamEntryCourse_Line` (unique on ExamEntryFormId, ExamCourseId, EarlierResultId, where `RemovedAt IS NULL`; two old courses may lead to one new course, ACA1 open point 8), `IX_ExamEntryCourse_ExamEntryFormId_ExamEventId`,
`IX_ExamEntryCourse_ExamCourseId_ExamEventId`, `IX_ExamEntryCourse_EntryType` (the retake and improvement lists), `IX_ExamEntryCourse_OfferingId`,
`IX_ExamEntryCourse_EarlierResultId`, `IX_ExamEntryCourse_MarkingSectionId`, `IX_ExamEntryCourse_CourseFeeDueId`, `IX_ExamEntryCourse_MakeUpSittingId_ExamCourseId`.
Check constraints: `CK_ExamEntryCourse_EntryType`; `CK_ExamEntryCourse_Source`: Regular has an `OfferingId` and no `EarlierResultId`, every other type the
opposite; `CK_ExamEntryCourse_Absence`: `IsAbsent` and `AbsenceRecordedAt` are both null or both set.
Seed data: none.

- The Facade offers a retake while the course is F and `EXM.RetakeAttempts` is not used up, an improvement up to `EXM.ImprovementGradeLimit` and
  `EXM.ImprovementCreditLimit`, and a special examination up to `EXM.SpecialExamCreditLimit`. Attempts and credits are counted from these rows and the results,
  and are not stored (FR-EXM-19).
- An absence can be corrected until the result is published; the audit log keeps the old value.
- A clash is computed from the sittings of the student's courses. The list of the Controller shows those without a `MakeUpSittingId`.

### exm.ExamBar

Purpose: a disciplinary decision that keeps a student out of examinations (the "eligibility hold" of Section 11.1). Requirements: FR-EXM-05, BR-33, BR-41. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| ExamEventId | int | No | FK | exm.ExamEvent.Id | |
| Reason | nvarchar(500) | No | | | shown to the student |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | type UFM or ORD |
| LiftedAt | datetimeoffset(0) | Yes | | | null: in force |
| LiftReason | nvarchar(500) | Yes | | | |
| LiftApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | |

Indexes: `UX_ExamBar_StudentId_ExamEventId` (unique, where `LiftedAt IS NULL`), `IX_ExamBar_StudentId`, `IX_ExamBar_ExamEventId`, `IX_ExamBar_ApprovalRecordId`,
`IX_ExamBar_LiftApprovalRecordId`.
Check constraints: `CK_ExamBar_Lifted`: the three lift columns are all null or all set.
Seed data: none.

The other reasons of BR-33 (not registered, no form, overdue dues, attendance standing, unpaid fine) are **not** stored. They are computed from their own
tables at every request, so that a payment opens the admit card at once. The report of blocked cards uses the same computation.

### exm.AdmitCard

Purpose: the admit card issued for a form. Requirements: FR-EXM-05, FR-EXM-07, BR-33. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryFormId | int | No | FK | exm.ExamEntryForm.Id | |
| CardNo | nvarchar(30) | No | UX | | printed on the card and on the attendance sheet |
| IssuedAt | datetimeoffset(0) | No | | | when all conditions were met |
| RevokedAt | datetimeoffset(0) | Yes | | | for example a bar, or a payment that was reversed |
| RevocationReason | nvarchar(500) | Yes | | | |

Indexes: `UX_AdmitCard_CardNo`, `UX_AdmitCard_ExamEntryFormId` (unique, where `RevokedAt IS NULL`), `IX_AdmitCard_ExamEntryFormId`.
Check constraints: `CK_AdmitCard_Revoked`: `RevokedAt` and `RevocationReason` are both null or both set.
Seed data: none.

The PDF is made from the current data at each download, so it always shows the latest dates and seats.

## Tables: routine, halls and seats

### exm.ExamSlot

Purpose: a date and time at which papers are sat. Requirements: FR-EXM-06, FR-EXM-07, BR-29, BR-34. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEventId | int | No | FK | exm.ExamEvent.Id | |
| ExamDate | date | No | IX | | |
| StartTime | time(0) | No | | | |
| EndTime | time(0) | No | | | |
| IsMakeUp | bit | No | | | 1: on a make-up day after the examination period |
| CancelledAt | datetimeoffset(0) | Yes | | | an empty slot of an earlier plan |

Indexes: `UX_ExamSlot_ExamEventId_ExamDate_StartTime_EndTime` (unique, where `CancelledAt IS NULL`), `UX_ExamSlot_Id_ExamEventId` (unique constraint; the sittings
refer to it), `IX_ExamSlot_ExamEventId`, `IX_ExamSlot_ExamDate`.
Check constraints: `CK_ExamSlot_Time`: `EndTime > StartTime`.
Seed data: none.

Papers of different length that start together have two slots; the Facade refuses a hall, an invigilator or a student in two slots that overlap. When a holiday is declared on a make-up day, its slot moves to the next working day and the students are told (Q-35).

### exm.ExamSitting

Purpose: a course sat in a slot. Requirements: FR-EXM-06, FR-EXM-07, BR-29, BR-34. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamSlotId | int | No | FK | exm.ExamSlot | composite key with ExamEventId |
| ExamCourseId | int | No | FK | exm.ExamCourse | composite key with ExamEventId |
| ExamEventId | int | No | FK | exm.ExamSlot, exm.ExamCourse | Denormalized: part of both composite keys, so that slot and course are of one event |
| IsMakeUp | bit | No | | | Denormalized: repeats the slot, for the unique index "one ordinary sitting per course" |
| CancelledAt | datetimeoffset(0) | Yes | | | no longer in the plan |

Indexes: `UX_ExamSitting_ExamCourseId_Ordinary` (unique on ExamCourseId, where `IsMakeUp = 0 AND CancelledAt IS NULL`),
`UX_ExamSitting_ExamSlotId_ExamCourseId` (unique, where `CancelledAt IS NULL`), `IX_ExamSitting_ExamSlotId_ExamEventId`,
`IX_ExamSitting_ExamCourseId_ExamEventId`, `UX_ExamSitting_Id_ExamSlotId` and `UX_ExamSitting_Id_ExamCourseId` (unique constraints; the seats and the make-up papers refer to them).
Check constraints: none.
Seed data: none.

The Facade checks that a batch and section have no two ordinary papers on one day, that the halls of a slot have enough seats, and that `IsMakeUp` agrees
with the slot. All sections of a batch sit a course together.

### exm.ExamHall

Purpose: a room used in a slot. Requirements: FR-EXM-08 to FR-EXM-10, SR-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamSlotId | int | No | FK | exm.ExamSlot.Id | |
| RoomId | int | No | FK | aca.Room.Id | a room with seat rows and columns |
| SeatRows | tinyint | No | | | Denormalized: the room as it was, because a printed plan must stay readable when the room changes (FR-EXM-08) |
| SeatColumns | tinyint | No | | | the same |
| ReleasedAt | datetimeoffset(0) | Yes | | | the hall is no longer used in this slot |

Indexes: `UX_ExamHall_ExamSlotId_RoomId` (unique, where `ReleasedAt IS NULL`), `UX_ExamHall_Id_ExamSlotId` (unique constraint; seats and invigilators
refer to it), `IX_ExamHall_ExamSlotId`, `IX_ExamHall_RoomId`.
Check constraints: `CK_ExamHall_Seats`: `SeatRows >= 1 AND SeatColumns >= 1`.
Seed data: none.

The Facade refuses a room that is used by another event or a class at the same time.

### exm.SeatAllocation

Purpose: the seat of a student for one paper. Requirements: FR-EXM-08, FR-EXM-09. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryCourseId | int | No | UX | exm.ExamEntryCourse.Id | |
| ExamSittingId | int | No | FK | exm.ExamSitting | composite key with ExamSlotId. The ordinary or the make-up sitting; the Facade checks that it is the one of the entry |
| ExamSlotId | int | No | FK | exm.ExamSitting, exm.ExamHall | Denormalized: part of both composite keys, so that the hall and the paper are of one slot |
| ExamHallId | int | Yes | FK | exm.ExamHall | composite key with ExamSlotId; null while the plan is made anew |
| SeatRow | tinyint | Yes | | | from 1 |
| SeatColumn | tinyint | Yes | | | from 1 |

Indexes: `UX_SeatAllocation_ExamEntryCourseId`, `UX_SeatAllocation_Seat` (unique on ExamHallId, SeatRow, SeatColumn, where `ExamHallId IS NOT NULL`),
`IX_SeatAllocation_ExamSittingId_ExamSlotId`, `IX_SeatAllocation_ExamHallId_ExamSlotId`.
Check constraints: `CK_SeatAllocation_Seat`: `ExamHallId`, `SeatRow` and `SeatColumn` are all null or all set, and row and column are `>= 1`.
Seed data: none.

A new plan first clears the seats and then fills them again in the same transaction, because two students may swap seats. A student without a hall is
listed for the Controller. After the publication every change of a seat is sent to the student.

### exm.InvigilationDuty

Purpose: who watches a hall in a slot. Requirements: FR-EXM-10, FR-FAC-07, FR-FAC-11. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamHallId | int | No | FK | exm.ExamHall | composite key with ExamSlotId |
| ExamSlotId | int | No | FK | exm.ExamHall | Denormalized: part of the composite key, for the unique index "one hall per person and slot" |
| FacultyId | int | No | FK | fac.Faculty.Id | |
| AssignedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current |
| EndReason | nvarchar(500) | Yes | | | |

Indexes: `UX_InvigilationDuty_ExamSlotId_FacultyId` (unique, where `EndedAt IS NULL`), `IX_InvigilationDuty_ExamHallId_ExamSlotId`,
`IX_InvigilationDuty_FacultyId_EndedAt`.
Check constraints: `CK_InvigilationDuty_Ended`: `EndedAt` and `EndReason` are both null or both set, and `EndedAt >= AssignedAt`.
Seed data: none.

## Tables: in-course marks

### exm.InCourseAssessment

Purpose: one test, or one component marked as a whole, of an offering. Requirements: FR-EXM-12, BR-13, BR-14, BR-16. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OfferingId | int | No | FK | aca.Offering.Id | |
| ComponentType | nvarchar(30) | No | | | ContinuousAssessment, LabPerformance, FinalLabTest, VivaVoce, Report, Presentation: what the course teacher marks in a theory or sessional course. A department may put any of them in its scheme (BR-14, FAC2). Reports and presentations of a project, thesis or internship are in StudentWorkMark |
| AssessmentNo | tinyint | No | | | 1 to 4 for class tests; 1 for a component marked as a whole |
| Kind | nvarchar(30) | No | | | ClassTest, MidSemesterTest, Assignment, WholeComponent (BR-13 allows one test to be replaced) |
| HeldOn | date | Yes | | | null: planned. The 2 weeks for showing the result count from it |
| MaxMarks | decimal(5,2) | No | | | what the paper was marked out of; scaled to the component |
| CancelledAt | datetimeoffset(0) | Yes | | | entered by mistake; only while it has no marks |

Indexes: `UX_InCourseAssessment_OfferingId_ComponentType_AssessmentNo` (unique, where `CancelledAt IS NULL`), `IX_InCourseAssessment_OfferingId`.
Check constraints: `CK_InCourseAssessment_ComponentType`; `CK_InCourseAssessment_Kind`; `CK_InCourseAssessment_KindOfComponent`: WholeComponent exactly when the component
is not ContinuousAssessment; `CK_InCourseAssessment_AssessmentNo`: `>= 1`; `CK_InCourseAssessment_MaxMarks`: `> 0 AND <= 100`.
Seed data: none.

How many tests are held and counted comes from the four `EXM.ClassTests...` parameters. The mark of the component is computed and not stored until the result
is published. Attendance has no row here: ACA2 computes it (FR-ACA-15).

### exm.InCourseMark

Purpose: the mark of a student in one assessment. Requirements: FR-EXM-12, BR-13, BR-14, BR-16. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| InCourseAssessmentId | int | No | FK | exm.InCourseAssessment.Id | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | registered for the offering; the Facade checks this |
| Marks | decimal(5,2) | Yes | | | null when absent |
| IsAbsent | bit | No | | | 1 counts as 0 (BR-16); in a final lab test or viva voce it gives F (BR-14) |
| MakeUpTestId | int | Yes | FK | exm.MakeUpTest.Id | set when the mark comes from an approved make-up |

Indexes: `UX_InCourseMark_InCourseAssessmentId_StudentId` (unique), `IX_InCourseMark_StudentId`, `UX_InCourseMark_MakeUpTestId` (unique, where not null).
Check constraints: `CK_InCourseMark_Marks`: `Marks` is null exactly when `IsAbsent = 1`, and otherwise `>= 0`; `CK_InCourseMark_MakeUp`: `MakeUpTestId IS NULL OR IsAbsent = 0`.
Seed data: none.

A mark is changed in place until the result sheet is submitted, and the audit log keeps every old value. The upper limit is `MaxMarks` of the assessment, which the Facade
checks. A missing row is a missing mark, and the result cannot be computed with one.

### exm.MakeUpTest

Purpose: a request for a make-up test and its approval. Requirements: FR-EXM-12, BR-16, UR-20, UR-23, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| InCourseAssessmentId | int | No | FK | exm.InCourseAssessment | the missed test; composite key with OfferingId |
| OfferingId | int | No | FK | exm.InCourseAssessment | Denormalized: for the unique index "one make-up per course" |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| Cause | nvarchar(30) | No | | | Illness, Accident, Bereavement |
| EvidenceDocumentId | int | Yes | FK | sec.UploadedDocument.Id | for example the medical certificate |
| Status | nvarchar(30) | No | IX | | Requested, Approved, Refused |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type MKUP; required once Approved |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | the Chairman |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |

Indexes: `UX_MakeUpTest_OfferingId_StudentId` (unique, where `Status <> 'Refused'`), `IX_MakeUpTest_InCourseAssessmentId_OfferingId`, `IX_MakeUpTest_StudentId`,
`IX_MakeUpTest_Status`, `IX_MakeUpTest_ApprovalRecordId`, `IX_MakeUpTest_EvidenceDocumentId`, `IX_MakeUpTest_DecidedBy`. `exm.InCourseAssessment` gets the unique constraint
`UX_InCourseAssessment_Id_OfferingId` for the composite key.
Check constraints: `CK_MakeUpTest_Cause`; `CK_MakeUpTest_Status`; `CK_MakeUpTest_Decided`: `DecidedBy` and `DecidedAt` are both null for Requested and both set otherwise;
`CK_MakeUpTest_Approved`: `Status <> 'Approved' OR ApprovalRecordId IS NOT NULL`; `CK_MakeUpTest_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`;
`CK_MakeUpTest_NotOwnApproval`: `DecidedBy <> CreatedBy` (BR-43).
Seed data: none.

## Tables: marks of examiners

### exm.ExaminerMark

Purpose: the mark that one examiner gives to one script or viva voce. Requirements: FR-EXM-13, FR-EXM-14, BR-18, BR-19, BR-31, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryCourseId | int | No | FK | exm.ExamEntryCourse.Id | |
| ExamDutyId | int | No | FK | exm.ExamDuty.Id | who marked, as which examiner and for which part |
| ComponentType | nvarchar(30) | No | | | SemesterFinal; FinalLabTest or VivaVoce for a retake of a sessional course (BR-19) and for a viva voce course |
| Marks | decimal(5,2) | No | | | a whole number (BR-18) |
| SubmittedAt | datetimeoffset(0) | Yes | | | null: a draft that only this examiner sees. Once set, the row never changes |
| SupersedesId | int | Yes | FK | exm.ExaminerMark.Id | the mark that this one replaces after a query or a re-scrutiny |
| IsCurrent | bit | No | | | 0 once replaced. Denormalized: versioning pattern (BR-42) |
| ChangeReason | nvarchar(500) | Yes | | | required with `SupersedesId` |

Indexes: `UX_ExaminerMark_Current` (unique on ExamEntryCourseId, ExamDutyId, ComponentType, where `IsCurrent = 1`), `UX_ExaminerMark_SupersedesId` (unique, where not
null), `IX_ExaminerMark_ExamEntryCourseId`, `IX_ExaminerMark_ExamDutyId_SubmittedAt` (mark submission per duty).
Check constraints: `CK_ExaminerMark_ComponentType`; `CK_ExaminerMark_Marks`: `>= 0 AND Marks = FLOOR(Marks)`; `CK_ExaminerMark_Change`: `SupersedesId` and `ChangeReason` are both
null or both set.
Seed data: none.

- The Facade gives an examiner the marks of the other one only after both have submitted (BR-43). The rows are saved for a whole bundle at once.
- When a duty moves to another person, the marks that were submitted stay valid; the new person marks only the rest. A draft of an ended duty counts nowhere.

### exm.ThirdExaminerCase

Purpose: a script whose two marks differ too much. Requirements: FR-EXM-13, BR-31, Section 12.1. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryCourseId | int | No | FK | exm.ExamEntryCourse.Id | |
| PaperPart | nvarchar(1) | Yes | | | A or B, for a paper with two parts |
| FirstMarkId | int | No | FK | exm.ExaminerMark.Id | the two marks that differed |
| SecondMarkId | int | No | FK | exm.ExaminerMark.Id | |
| ExamDutyId | int | Yes | FK | exm.ExamDuty.Id | the third examiner whom the chairman names; null: not named yet |
| ClosedAt | datetimeoffset(0) | Yes | | | the third mark is there, or a corrected mark ended the difference |

Indexes: `UX_ThirdExaminerCase_ExamEntryCourseId_PaperPart` (unique, where `ClosedAt IS NULL`), `IX_ThirdExaminerCase_ExamEntryCourseId`, `IX_ThirdExaminerCase_ExamDutyId`,
`IX_ThirdExaminerCase_FirstMarkId`, `IX_ThirdExaminerCase_SecondMarkId`.
Check constraints: `CK_ThirdExaminerCase_PaperPart`: null, A or B; `CK_ThirdExaminerCase_Marks`: `FirstMarkId <> SecondMarkId`.
Seed data: none.

The case is kept because `EXM.ThirdExaminerTrigger` may change later. The final mark follows from the marks by BR-31 and is stored only with the result.

### exm.StudentWorkDuty

Purpose: who supervises and examines the project, thesis or internship of one student. Requirements: FR-EXM-14, BR-15, BR-31. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| CurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | not the offering, because a project over two semesters has one in each |
| DutyType | nvarchar(30) | No | | | Supervisor, SecondExaminer, ThirdExaminer, BoardMember |
| FacultyId | int | Yes | FK | fac.Faculty.Id | |
| ExternalExaminerId | int | Yes | FK | fac.ExternalExaminer.Id | |
| Title | nvarchar(500) | Yes | | | the title of the work; only on the row of the supervisor |
| AssignedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current |
| EndReason | nvarchar(500) | Yes | | | |

Indexes: `UX_StudentWorkDuty_Examiner` (unique on StudentId, CurriculumCourseId, DutyType, where `EndedAt IS NULL AND DutyType <> 'BoardMember'`),
`UX_StudentWorkDuty_Faculty` (unique on StudentId, CurriculumCourseId, DutyType, FacultyId, where `EndedAt IS NULL AND FacultyId IS NOT NULL`), `UX_StudentWorkDuty_External`
(the same with ExternalExaminerId), `IX_StudentWorkDuty_StudentId`, `IX_StudentWorkDuty_CurriculumCourseId`, `IX_StudentWorkDuty_FacultyId_EndedAt`, `IX_StudentWorkDuty_ExternalExaminerId_EndedAt`.
Check constraints: `CK_StudentWorkDuty_DutyType`; `CK_StudentWorkDuty_Person`: the person check; `CK_StudentWorkDuty_Title`: `Title IS NULL OR DutyType = 'Supervisor'`;
`CK_StudentWorkDuty_Ended`: `EndedAt` and `EndReason` are both null or both set, and `EndedAt >= AssignedAt`.
Seed data: none.

The Facade checks that supervisor, second and third examiner are different persons and that a board has 3 members. An internship has a supervisor and a board only.

### exm.StudentWorkMark

Purpose: the mark of one of these persons. Requirements: FR-EXM-14, BR-15, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryCourseId | int | No | FK | exm.ExamEntryCourse.Id | the attempt that is graded |
| StudentWorkDutyId | int | No | FK | exm.StudentWorkDuty.Id | the Facade checks the student |
| ComponentType | nvarchar(30) | No | | | Report, Presentation |
| Marks | decimal(5,2) | No | | | a whole number |
| SubmittedAt | datetimeoffset(0) | Yes | | | as in `exm.ExaminerMark` |
| SupersedesId | int | Yes | FK | exm.StudentWorkMark.Id | the same |
| IsCurrent | bit | No | | | the same |
| ChangeReason | nvarchar(500) | Yes | | | the same |

Indexes: `UX_StudentWorkMark_Current` (unique on ExamEntryCourseId, StudentWorkDutyId, ComponentType, where `IsCurrent = 1`), `UX_StudentWorkMark_SupersedesId` (unique, where not
null), `IX_StudentWorkMark_ExamEntryCourseId`, `IX_StudentWorkMark_StudentWorkDutyId`.
Check constraints: `CK_StudentWorkMark_ComponentType`; `CK_StudentWorkMark_Marks`: `>= 0 AND Marks = FLOOR(Marks)`; `CK_StudentWorkMark_Change`: as in `exm.ExaminerMark`.
Seed data: none.

A third examiner is needed when the reports of the first two differ by 20% or more of the maximum. The missing row of the third examiner shows the open case.

## Tables: tabulation and results

### exm.ResultSheet

Purpose: the results of one committee in one event, from the computation to the publication. Requirements: FR-EXM-15, FR-EXM-16, BR-32, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEventId | int | No | FK | exm.ExamEvent.Id | |
| ExamCommitteeId | int | No | FK | exm.ExamCommittee.Id | |
| Status | nvarchar(30) | No | IX | | Open, Tabulation, Submitted, Published |
| RoundNo | int | No | | | default 1; goes up when marks change during the tabulation, and both tabulators confirm again |
| SubmittedBy | int | Yes | FK | sec.UserAccount.Id | the committee chairman |
| SubmittedAt | datetimeoffset(0) | Yes | | | against `EXM.ResultSubmissionDays` |
| ReturnReason | nvarchar(500) | Yes | | | why the Controller sent the last submission back |
| PublishedBy | int | Yes | FK | sec.UserAccount.Id | the Controller |
| PublishedAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_ResultSheet_ExamEventId_ExamCommitteeId` (unique), `IX_ResultSheet_ExamCommitteeId`, `IX_ResultSheet_Status`, `IX_ResultSheet_SubmittedBy`,
`IX_ResultSheet_PublishedBy`.
Check constraints: `CK_ResultSheet_Status`; `CK_ResultSheet_RoundNo`: `>= 1`; `CK_ResultSheet_Submitted`: `SubmittedBy` and `SubmittedAt` are both set for Submitted and Published,
otherwise both null; `CK_ResultSheet_Published`: `PublishedBy` and `PublishedAt` are both set for Published, otherwise both null; `CK_ResultSheet_NotOwnApproval`:
`PublishedBy <> SubmittedBy` (BR-43).
Seed data: none.

- **Totals, grades and GPAs before the publication are computed and not stored**, so the tabulation sheet always shows the marks as they are. The publication writes the results in
  one transaction (SR-12).
- The days remaining count from the last ordinary or make-up slot of the committee's courses.

### exm.TabulationCheck

Purpose: the confirmation of one tabulator. Requirements: FR-EXM-15, BR-32, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ResultSheetId | int | No | FK | exm.ResultSheet.Id | |
| RoundNo | int | No | | | the round that was checked; only confirmations of the current round count |
| ExamDutyId | int | No | FK | exm.ExamDuty.Id | the duty as a tabulator |
| ConfirmedAt | datetimeoffset(0) | No | | | |

Indexes: `UX_TabulationCheck_ResultSheetId_RoundNo_ExamDutyId` (unique), `IX_TabulationCheck_ExamDutyId`.
Check constraints: none.
Seed data: none.

A tabulator does not see whether the other one has confirmed before the own confirmation.

### exm.MarkQuery

Purpose: a doubt of a tabulator, returned to the person who entered the mark. Requirements: FR-EXM-15, Section 12.2. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ResultSheetId | int | No | FK | exm.ResultSheet.Id | |
| ExamDutyId | int | No | FK | exm.ExamDuty.Id | the tabulator who asks |
| ExamEntryCourseId | int | No | FK | exm.ExamEntryCourse.Id | |
| ComponentType | nvarchar(30) | No | | | the values of `exm.MarkSchemeComponent` |
| AskedUserId | int | No | FK | sec.UserAccount.Id | who entered the mark and may now change it |
| Question | nvarchar(1000) | No | | | |
| Answer | nvarchar(1000) | Yes | | | |
| AnsweredAt | datetimeoffset(0) | Yes | | | null: open; an open query stops the submission |

Indexes: `IX_MarkQuery_ResultSheetId_AnsweredAt`, `IX_MarkQuery_ExamDutyId`, `IX_MarkQuery_ExamEntryCourseId`, `IX_MarkQuery_AskedUserId_AnsweredAt`.
Check constraints: `CK_MarkQuery_ComponentType`; `CK_MarkQuery_Answered`: `Answer` and `AnsweredAt` are both null or both set.
Seed data: none.

### exm.CourseResult

Purpose: the published result of one attempt, in versions. Requirements: FR-EXM-16 to FR-EXM-19, FR-EXM-22 to FR-EXM-26, BR-14, BR-17 to BR-20, BR-24, BR-32, BR-35, BR-42, FR-SEC-14. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| CurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | the course of the **first** attempt. It stays the same for every later attempt, also after a readmission to another curriculum version |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | the semester of the examination |
| AttemptNo | tinyint | No | | | 1, 2, 3 ... per student and course |
| EntryType | nvarchar(30) | No | | | Regular, Retake, Improvement, Special. Denormalized: a migrated result has no entry |
| ExamEntryCourseId | int | Yes | FK | exm.ExamEntryCourse.Id | null only for a migrated result |
| ResultSheetId | int | Yes | FK | exm.ResultSheet.Id | the same |
| VersionNo | int | No | | | 1, 2, 3 ... per attempt |
| SupersedesId | int | Yes | FK | exm.CourseResult.Id | the version that this one replaces |
| IsCurrent | bit | No | | | 0 once replaced |
| Cause | nvarchar(30) | No | | | Publication, Completion, Migration, UnfairMeansReport (withheld until the decision), Release, Correction, Rescrutiny, UnfairMeans, Readmission |
| Status | nvarchar(30) | No | IX | | Graded, Absent, Expelled, Withheld, Incomplete, Cancelled (FR-EXM-17) |
| TotalMarks | decimal(5,2) | Yes | | | Denormalized: kept as published (BR-18, BR-32) |
| LetterGrade | nvarchar(5) | Yes | | | the same |
| GradePoint | decimal(3,2) | Yes | | | the same |
| Credits | decimal(4,1) | No | | | Denormalized: the credits of the course as printed |
| IsReplaced | bit | No | | | default 0; 1: marked (R) and left out of GPA and CGPA. Denormalized: every GPA and transcript filters on it (FR-EXM-18) |
| GradingScaleId | int | Yes | FK | exm.GradingScale.Id | the version used (FR-EXM-26) |
| AttendanceScaleId | int | Yes | FK | aca.AttendanceScale.Id | ACA2. The version used (FR-EXM-26) |
| Reason | nvarchar(500) | Yes | | | required for every cause except Publication, Completion and Migration |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type CORR, UFM or READ, by the cause; not for UnfairMeansReport, which comes before any decision |
| PublishedAt | datetimeoffset(0) | No | | | |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a migrated result |

Indexes: `UX_CourseResult_Current` (unique on StudentId, CurriculumCourseId, AttemptNo, where `IsCurrent = 1`), `UX_CourseResult_Version` (unique on StudentId, CurriculumCourseId,
AttemptNo, VersionNo), `UX_CourseResult_SupersedesId` (unique, where not null), `IX_CourseResult_StudentId_AcademicTermId`, `IX_CourseResult_CurriculumCourseId_LetterGrade` (the backlog per
course), `IX_CourseResult_AcademicTermId`, `IX_CourseResult_Status`, `IX_CourseResult_ExamEntryCourseId`, `IX_CourseResult_ResultSheetId`, `IX_CourseResult_GradingScaleId`,
`IX_CourseResult_AttendanceScaleId`, `IX_CourseResult_ApprovalRecordId`, `IX_CourseResult_ImportBatchId`.
Check constraints:

- `CK_CourseResult_EntryType`, `CK_CourseResult_Cause`, `CK_CourseResult_Status`: the values above; `CK_CourseResult_AttemptNo`, `CK_CourseResult_VersionNo`: `>= 1`.
- `CK_CourseResult_Grade`: Graded has a total, letter, point and `GradingScaleId`; Absent and Expelled have F and 0.00; Withheld and Incomplete have none of the three. Cancelled keeps those of the version before.
- `CK_CourseResult_Total`: `TotalMarks IS NULL OR TotalMarks BETWEEN 0 AND 100`; `CK_CourseResult_GradePoint`: null or `BETWEEN 0 AND 4`.
- `CK_CourseResult_Version`: `SupersedesId` is null exactly when `VersionNo = 1`.
- `CK_CourseResult_Reason`: `Cause IN ('Publication', 'Completion', 'Migration') OR Reason IS NOT NULL`; `CK_CourseResult_Approval`: `Cause IN ('Publication', 'Completion', 'Migration', 'UnfairMeansReport') OR ApprovalRecordId IS NOT NULL`;
  `CK_CourseResult_Report`: `Cause <> 'UnfairMeansReport' OR Status = 'Withheld'`.
- `CK_CourseResult_Source`: `ImportBatchId` is set, or `ExamEntryCourseId` and `ResultSheetId` are both set.

Seed data: none.

- **A version never changes**, except that `IsCurrent` is cleared by the next version, and `IsReplaced` is set or cleared when another attempt of the course is published or corrected. The audit log
  keeps both.
- **Which attempt counts** (BR-18 to BR-20): after a retake or special examination the newest one; after an improvement the better one, and the first at a tie. All the others are marked (R). A
  Cancelled result counts nowhere.
- **After a change of curriculum** the attempts of a course stay together under the first `CurriculumCourseId`, so an F never escapes its retake. Which course of the new curriculum they fulfil follows from the equivalence table;
  which course was examined follows from the entry.
- A result that changes under BR-35 or with a readmission gets a new version with that cause.
- **A project over two semesters** (FR-EXM-17, ACA1 open point 2): the first semester publishes version 1 as Incomplete, without an effect on GPA and CGPA. The second one publishes the grade as version 2 of the same attempt, with the
  cause Completion and its own term, entry and result sheet. Its credits count there.

### exm.CourseResultComponent

Purpose: the marks per component behind a version. Requirements: FR-EXM-15, FR-EXM-25, BR-19, BR-20, NFR-DAT-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CourseResultId | int | No | FK | exm.CourseResult.Id | |
| ComponentType | nvarchar(30) | No | | | the values of `exm.MarkSchemeComponent` |
| MaxMarks | decimal(5,2) | No | | | Denormalized: as published |
| Marks | decimal(5,2) | No | | | Denormalized: as published. A retake reads the carried in-course marks here |

Indexes: `UX_CourseResultComponent_CourseResultId_ComponentType` (unique).
Check constraints: `CK_CourseResultComponent_ComponentType`; `CK_CourseResultComponent_Marks`: `Marks BETWEEN 0 AND MaxMarks`.
Seed data: none.

A migrated result may have no components, when the old files show only the total. Its in-course marks are then entered before a retake.

### exm.SemesterResult

Purpose: GPA and CGPA of a student after a semester or event, in versions. Requirements: FR-EXM-15, FR-EXM-16, FR-EXM-22, FR-EXM-25, FR-EXM-27, BR-18, BR-23, BR-26. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| ResultSheetId | int | Yes | FK | exm.ResultSheet.Id | the publication that made it; null for a migrated one |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | |
| YearNo | tinyint | Yes | | | Denormalized: the year and semester that the student studied then, because a readmission changes the batch (BR-24). Null for a student with only retake courses left |
| SemesterNo | tinyint | Yes | | | the same |
| IsSpecial | bit | No | | | 1: after a special examination |
| Status | nvarchar(30) | No | IX | | Published, Pending (a course is Withheld, so the points wait), Cancelled (the semester is repeated, BR-24) |
| Cause | nvarchar(30) | No | | | Publication, Migration, Release, Correction, Retake, Readmission |
| Gpa | decimal(3,2) | Yes | | | Denormalized: as published. Null while Pending, and for a student who had only retake courses. An Incomplete course is left out |
| Cgpa | decimal(3,2) | Yes | | | Denormalized: as published. Null only while Pending |
| CreditsCounted | decimal(5,1) | No | | | the credits behind the CGPA |
| CreditsEarned | decimal(5,1) | No | | | passed credits so far |
| VersionNo | int | No | | | |
| SupersedesId | int | Yes | FK | exm.SemesterResult.Id | |
| IsCurrent | bit | No | | | |
| Reason | nvarchar(500) | Yes | | | required after version 1: which change caused it |
| PublishedAt | datetimeoffset(0) | No | | | |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | |

Indexes: `UX_SemesterResult_Current` (unique on StudentId, AcademicTermId, IsSpecial, where `IsCurrent = 1`), `UX_SemesterResult_Version` (unique on StudentId, AcademicTermId, IsSpecial, VersionNo),
`UX_SemesterResult_SupersedesId` (unique, where not null), `IX_SemesterResult_ResultSheetId`, `IX_SemesterResult_AcademicTermId_YearNo_SemesterNo`, `IX_SemesterResult_Status`, `IX_SemesterResult_ImportBatchId`.
Check constraints: `CK_SemesterResult_Status`; `CK_SemesterResult_Cause`; `CK_SemesterResult_Semester`: `YearNo` (`BETWEEN 1 AND 4`) and `SemesterNo` (`IN (1, 2)`) are both null or both set; `CK_SemesterResult_Points`: each of the two
is null or `BETWEEN 0 AND 4`, both are null when Pending, `Cgpa` is set when Published, and a set `Gpa` needs a `YearNo`; `CK_SemesterResult_Cancelled`: `Status = 'Cancelled'` exactly when `Cause = 'Readmission'`;
`CK_SemesterResult_Credits`: `CreditsEarned >= 0 AND CreditsEarned <= CreditsCounted`; `CK_SemesterResult_Version`: `VersionNo >= 1`, and `SupersedesId` is null exactly when `VersionNo = 1`, otherwise with a `Reason`;
`CK_SemesterResult_Source`: `ImportBatchId IS NOT NULL OR ResultSheetId IS NOT NULL`.
Seed data: none.

- `decimal(5,1)` for the sums of credits, because a program has 140 credits or more and stays below 1000.
- A correction of an earlier semester gives new versions of all later semesters too, because their CGPA changes.
- **A readmission** gives each repeated semester a new version with the status Cancelled, which keeps the old points for the history. Grade sheets, transcripts and the promotion check leave it out, so a repeated semester appears once.
- **A retake, improvement or special examination** changes the GPA of the semester in which the course was studied: that semester gets a new version with the cause Retake, and the new CGPA stands in the row of the semester of the
  examination (open point 11).
- Merit positions (BR-26) are computed from the CGPA and the total marks of the graduates (STU2) and are not stored.

### exm.CgpaDifference

Purpose: a migrated CGPA that differs from the official tabulation, and how the Controller settled it. Requirements: FR-SEC-14 (IMPORT-3). Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| ImportBatchId | int | No | FK | sec.ImportBatch.Id | |
| SemesterResultId | int | No | FK | exm.SemesterResult.Id | the migrated row with the CGPA that the system computed |
| OfficialCgpa | decimal(3,2) | No | | | as in the old tabulation |
| ComputedCgpa | decimal(3,2) | No | | | Denormalized: as found on the day of the import, because a later correction changes the row |
| SettledBy | int | Yes | FK | sec.UserAccount.Id | the Controller |
| SettledAt | datetimeoffset(0) | Yes | | | null: open |
| SettlementNote | nvarchar(500) | Yes | | | what was wrong and what was done |

Indexes: `UX_CgpaDifference_SemesterResultId` (unique), `IX_CgpaDifference_StudentId`, `IX_CgpaDifference_ImportBatchId_SettledAt`, `IX_CgpaDifference_SettledBy`.
Check constraints: `CK_CgpaDifference_Differs`: `OfficialCgpa <> ComputedCgpa`; `CK_CgpaDifference_Points`: both `BETWEEN 0 AND 4`; `CK_CgpaDifference_Settled`: the three settlement columns are all null or all set.
Seed data: none.

A wrong mark is put right with a correction of the result (FR-EXM-22). The go-live waits until no row is open.

## Tables: unfair means and re-scrutiny

### exm.UnfairMeansCase

Purpose: a report of unfair means and the decision on it. Requirements: FR-EXM-24, BR-35, BR-41. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ExamEntryCourseId | int | No | FK | exm.ExamEntryCourse.Id | the student, course and event follow from it |
| ReportedOn | date | No | | | |
| Description | nvarchar(2000) | No | | | |
| ReportDocumentId | int | Yes | FK | sec.UploadedDocument.Id | the scanned report |
| Effect | nvarchar(30) | Yes | IX | | null: undecided. CourseCancelled, SemesterCancelled, SuspendedForPeriod, Expelled, NotProven (open point 1) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type UFM: the decision of the Unfair Means Committee |
| StudentStatusHistoryId | int | Yes | FK | stu.StudentStatusHistory.Id | the status that followed, for a suspension, an expulsion or a readmission |

Indexes: `UX_UnfairMeansCase_ExamEntryCourseId` (unique, where `Effect IS NULL`), `IX_UnfairMeansCase_ExamEntryCourseId`, `IX_UnfairMeansCase_Effect`, `IX_UnfairMeansCase_ReportDocumentId`,
`IX_UnfairMeansCase_ApprovalRecordId`, `IX_UnfairMeansCase_StudentStatusHistoryId`.
Check constraints: `CK_UnfairMeansCase_Effect`; `CK_UnfairMeansCase_Decided`: `Effect` and `ApprovalRecordId` are both null or both set; `CK_UnfairMeansCase_Status`:
`StudentStatusHistoryId IS NULL OR Effect IN ('SemesterCancelled', 'SuspendedForPeriod', 'Expelled')`.
Seed data: none.

An undecided case publishes the course as Withheld. A report after the publication gives it a new version, Withheld (cause UnfairMeansReport), and the decision another one (cause UnfairMeans, or Release). The examination office records the case;
the status itself is changed by the Registrar (BR-44).

### exm.RescrutinyRequest

Purpose: a request for re-scrutiny and its outcome. Requirements: FR-EXM-23, BR-36, UR-13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CourseResultId | int | No | FK | exm.CourseResult.Id | the version that the student doubts |
| AppliedAt | datetimeoffset(0) | No | | | within `EXM.RescrutinyWindowDays` of the publication |
| FeeDueId | int | No | FK | fin.Due.Id | FIN1. The committee sees the request once it is paid |
| Outcome | nvarchar(30) | Yes | IX | | null: open. Unchanged, Changed, Lapsed (not paid in time) |
| OutcomeNote | nvarchar(1000) | Yes | | | what the committee found |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| NewCourseResultId | int | Yes | FK | exm.CourseResult.Id | the corrected version, published by the Controller |

Indexes: `UX_RescrutinyRequest_CourseResultId_Open` (unique on CourseResultId, where `Outcome IS NULL`), `IX_RescrutinyRequest_CourseResultId`, `IX_RescrutinyRequest_Outcome`, `UX_RescrutinyRequest_FeeDueId` (unique), `UX_RescrutinyRequest_NewCourseResultId` (unique, where not null).
Check constraints: `CK_RescrutinyRequest_Outcome`; `CK_RescrutinyRequest_Decided`: `Outcome` and `DecidedAt` are both null or both set; `CK_RescrutinyRequest_New`: `NewCourseResultId IS NULL OR Outcome = 'Changed'`.
Seed data: none.

After a request that lapsed the student may apply again inside the window; after a decision the Facade refuses a second one for the same version.

## Tables: issued documents

### exm.IssuedDocument

Purpose: every numbered document that the university gives to a student. Requirements: FR-EXM-25, FR-WEB-09, FR-STU-18, FR-STU-20, FR-STU-21, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DocumentType | nvarchar(30) | No | | | GradeSheet, Transcript, Testimonial, ProvisionalCertificate, OriginalCertificate |
| DocumentNo | nvarchar(30) | No | UX | | printed on the document, never used again |
| QrToken | char(32) | No | UX | | 128 random bits in hexadecimal; the QR code holds the address of the verification page with it. Kept readable, because a reprint needs the same code |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| StudentName | nvarchar(200) | No | | | Denormalized: as printed (FR-WEB-09) |
| ProgramName | nvarchar(200) | No | | | the same |
| Cgpa | decimal(3,2) | Yes | | | the same |
| DegreeName | nvarchar(200) | Yes | | | the same; for the certificates |
| HasDistinction | bit | No | | | the same (BR-25) |
| SemesterResultId | int | Yes | FK | exm.SemesterResult.Id | the version behind a grade sheet or transcript |
| IssueDate | date | No | | | |
| FileDocumentId | int | Yes | FK | sec.UploadedDocument.Id | the PDF as it was issued |
| ReplacesId | int | Yes | FK | exm.IssuedDocument.Id | the earlier document, for a duplicate or a corrected one |
| IsDuplicate | bit | No | | | 1: prints "Duplicate" (BR-37) |
| RevokedAt | datetimeoffset(0) | Yes | | | null: valid |
| RevocationReason | nvarchar(500) | Yes | | | not shown on the verification page |

Indexes: `UX_IssuedDocument_DocumentNo`, `UX_IssuedDocument_QrToken`, `IX_IssuedDocument_StudentId_DocumentType`, `IX_IssuedDocument_SemesterResultId`, `IX_IssuedDocument_FileDocumentId`,
`IX_IssuedDocument_ReplacesId`.
Check constraints: `CK_IssuedDocument_DocumentType`; `CK_IssuedDocument_Cgpa`: null or `BETWEEN 0 AND 4`; `CK_IssuedDocument_Degree`: `DegreeName` is set for the two certificates;
`CK_IssuedDocument_Revoked`: `RevokedAt` and `RevocationReason` are both null or both set.
Seed data: none.

- When a published result is corrected, the Facade revokes the grade sheets and transcripts that show it and lists them for the Controller.
- An unknown number and a wrong token give the same answer, and the page is rate limited (FR-WEB-09).

## Tables: attainment of course outcomes

### exm.OutcomeItem

Purpose: a test, component or question of the final paper that is mapped to a course outcome. Requirements: FR-EXM-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OfferingId | int | No | FK | aca.Offering.Id | |
| CourseOutcomeId | int | No | FK | aca.CourseOutcome.Id | of the course of the offering; the Facade checks this |
| ComponentType | nvarchar(30) | No | | | the values of `exm.MarkSchemeComponent`, except Attendance |
| InCourseAssessmentId | int | Yes | FK | exm.InCourseAssessment.Id | one test, whose marks exist already |
| QuestionLabel | nvarchar(20) | Yes | | | a question of the final paper, for example 3(b) |
| MaxMarks | decimal(5,2) | No | | | |
| IsActive | bit | No | | | default 1; off instead of removed |

Indexes: `UX_OutcomeItem` (unique on OfferingId, CourseOutcomeId, ComponentType, InCourseAssessmentId, QuestionLabel), `IX_OutcomeItem_CourseOutcomeId`, `IX_OutcomeItem_InCourseAssessmentId`.
Check constraints: `CK_OutcomeItem_ComponentType`; `CK_OutcomeItem_MaxMarks`: `> 0 AND <= 100`; `CK_OutcomeItem_Question`: `QuestionLabel IS NULL OR ComponentType = 'SemesterFinal'`;
`CK_OutcomeItem_Source`: `InCourseAssessmentId IS NULL OR QuestionLabel IS NULL`.
Seed data: none.

### exm.OutcomeItemMark

Purpose: the marks of a student in a mapped question, where the whole mark is not enough. Requirements: FR-EXM-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OutcomeItemId | int | No | FK | exm.OutcomeItem.Id | an item with a `QuestionLabel` |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| Marks | decimal(5,2) | No | | | never part of a grade (open point 5) |

Indexes: `UX_OutcomeItemMark_OutcomeItemId_StudentId` (unique), `IX_OutcomeItemMark_StudentId`.
Check constraints: `CK_OutcomeItemMark_Marks`: `>= 0`.
Seed data: none.

### exm.OutcomeAttainment

Purpose: the attainment of a course outcome in an offering, as computed after the publication. Requirements: FR-EXM-28, FR-ACA-19. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OfferingId | int | No | FK | aca.Offering.Id | |
| CourseOutcomeId | int | No | FK | aca.CourseOutcome.Id | |
| TargetPercent | decimal(5,2) | No | | | Denormalized: `EXM.CoAttainmentTarget` as it was (SR-03) |
| StudentsCounted | int | No | | | Denormalized: evidence for the accreditation, kept as it was at the publication |
| StudentsReached | int | No | | | the same; the share is computed from the two |
| ComputedAt | datetimeoffset(0) | No | | | |

Indexes: `UX_OutcomeAttainment_OfferingId_CourseOutcomeId` (unique), `IX_OutcomeAttainment_CourseOutcomeId`.
Check constraints: `CK_OutcomeAttainment_Students`: `StudentsReached BETWEEN 0 AND StudentsCounted`; `CK_OutcomeAttainment_Target`: `BETWEEN 0 AND 100`.
Seed data: none.

A correction of a result computes the row again in place; the audit log keeps the old values.

## Audit log (FR-SEC-07)

Changes to all 36 tables go to the audit log, with the old and new values.

- The System Administrator sees that a mark or grade changed but not its value (Q-05). This holds for the marks, totals, letters, points, GPA and CGPA of InCourseMark, ExaminerMark, StudentWorkMark,
  CourseResult, CourseResultComponent, SemesterResult, OutcomeItemMark and IssuedDocument.
- Until both examiners have submitted, the values of ExaminerMark and StudentWorkMark are hidden from **every** reader of the log (BR-43).
- `IssuedDocument.QrToken` is never logged.
- Seats and imported results are logged as one entry per plan or import, not one per row.

## Permissions (seed of sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| EXM.Scale.Manage | ControllerOfExaminations |
| EXM.Event.Manage | ControllerOfExaminations |
| EXM.Schedule.Manage (routine, clashes, halls, seats, invigilators) | ControllerOfExaminations, ExamOfficeStaff |
| EXM.Schedule.Publish | ControllerOfExaminations |
| EXM.Schedule.View | ControllerOfExaminations, ExamOfficeStaff, Registrar, DepartmentChairman, DepartmentCoordinator |
| EXM.Committee.Manage | DepartmentChairman |
| EXM.Committee.View | ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| EXM.Duty.Assign | ExaminationCommitteeChairman |
| EXM.Entry.View (forms, admit cards, block reasons) | ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| EXM.Attendance.Record | ExamOfficeStaff |
| EXM.InCourseMark.Enter | Teacher |
| EXM.MakeUpTest.Request | DepartmentCoordinator |
| EXM.MakeUpTest.Approve | DepartmentChairman |
| EXM.ExaminerMark.Enter | Examiner, Teacher |
| EXM.Tabulation.Check | Tabulator |
| EXM.Result.Submit | ExaminationCommitteeChairman |
| EXM.Result.Publish | ControllerOfExaminations |
| EXM.Result.Correct (also settles the CGPA differences of the import) | ControllerOfExaminations |
| EXM.Result.View | ControllerOfExaminations, ExamOfficeStaff, Registrar, DepartmentChairman, DepartmentCoordinator |
| EXM.Result.Export (export) | ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman |
| EXM.UnfairMeans.Record | ExamOfficeStaff, ControllerOfExaminations |
| EXM.Rescrutiny.Decide | ExaminationCommitteeChairman |
| EXM.Document.Issue | ControllerOfExaminations |

- A department role acts only in its own department, and the roles of a committee, an examiner or a tabulator only in their current duty (SR-04). `EXM.InCourseMark.Enter` needs the current assignment
  of FAC2, and `EXM.ExaminerMark.Enter` a current row in ExamDuty or StudentWorkDuty.
- A department sees results only after the publication; before it, only the committee does.
- A student sees their own forms, cards, seats, in-course marks and published results without a permission.
- FR-EXM-01, FR-EXM-09, FR-EXM-22 and UR-24 to UR-29 name most of these roles; the others are proposals (open point 9).

## Relationships

The `CreatedBy` and `UpdatedBy` links to `UserAccount`, and the links to a person (`Faculty`, `ExternalExaminer`), are left out.

```mermaid
erDiagram
    Department ||--o{ GradingScale : "graded by"
    GradingScale ||--o{ GradingScaleGrade : "made of"
    AcademicTerm ||--o{ ExamEvent : "examined in"
    Batch ||--o{ ExamCommittee : "examined by"
    AcademicTerm ||--o{ ExamCommittee : "sits in"
    ExamCommittee ||--o{ ExamCommitteeMember : has
    ExamEvent ||--o{ ExamCourse : examines
    ExamCommittee ||--o{ ExamCourse : "responsible for"
    CurriculumCourse ||--o{ ExamCourse : "examined as"
    ExamCommittee ||--o{ ExamDuty : assigns
    ExamCourse |o--o{ ExamDuty : "examined by"

    ExamEvent ||--o{ ExamEntryForm : receives
    Student ||--o{ ExamEntryForm : submits
    ExamEntryForm ||--o{ ExamEntryCourse : lists
    ExamCourse ||--o{ ExamEntryCourse : "entered for"
    Offering |o--o{ ExamEntryCourse : "attended as"
    CourseResult |o--o{ ExamEntryCourse : "to be replaced by"
    Student ||--o{ ExamBar : "barred by"
    ExamEvent ||--o{ ExamBar : "closed by"
    ExamEntryForm ||--o{ AdmitCard : "admits with"

    ExamEvent ||--o{ ExamSlot : "held in"
    ExamSlot ||--o{ ExamSitting : contains
    ExamCourse ||--o{ ExamSitting : "sat in"
    ExamSlot ||--o{ ExamHall : uses
    Room ||--o{ ExamHall : "used as"
    ExamSitting ||--o{ SeatAllocation : seats
    ExamHall |o--o{ SeatAllocation : "seats in"
    ExamEntryCourse ||--o| SeatAllocation : "sits at"
    ExamHall ||--o{ InvigilationDuty : "watched by"

    Offering ||--o{ InCourseAssessment : "assessed by"
    InCourseAssessment ||--o{ InCourseMark : gives
    Student ||--o{ InCourseMark : earns
    InCourseAssessment ||--o{ MakeUpTest : "made up by"
    MakeUpTest |o--o| InCourseMark : "marked as"
    ExamEntryCourse ||--o{ ExaminerMark : "marked with"
    ExamDuty ||--o{ ExaminerMark : enters
    ExamEntryCourse ||--o{ ThirdExaminerCase : "re-marked in"
    Student ||--o{ StudentWorkDuty : "supervised by"
    StudentWorkDuty ||--o{ StudentWorkMark : enters
    ExamEntryCourse ||--o{ StudentWorkMark : "marked with"

    ExamEvent ||--o{ ResultSheet : "results in"
    ExamCommittee ||--o{ ResultSheet : prepares
    ResultSheet ||--o{ TabulationCheck : "confirmed by"
    ResultSheet ||--o{ MarkQuery : "queried by"
    ExamDuty ||--o{ TabulationCheck : confirms
    ExamDuty ||--o{ MarkQuery : asks
    ExamDuty |o--o{ ThirdExaminerCase : "decided by"
    CurriculumCourse ||--o{ StudentWorkDuty : "supervised in"
    Student ||--o{ CourseResult : earns
    CurriculumCourse ||--o{ CourseResult : "graded in"
    Student ||--o{ SemesterResult : earns
    SemesterResult ||--o| CgpaDifference : "differs in"
    ResultSheet |o--o{ CourseResult : publishes
    ExamEntryCourse |o--o{ CourseResult : "ends in"
    CourseResult |o--o| CourseResult : replaces
    CourseResult ||--o{ CourseResultComponent : "made of"
    GradingScale |o--o{ CourseResult : grades
    ResultSheet |o--o{ SemesterResult : publishes
    SemesterResult |o--o| SemesterResult : replaces
    ExamEntryCourse ||--o{ UnfairMeansCase : "reported in"
    CourseResult ||--o| RescrutinyRequest : "doubted in"
    Student ||--o{ IssuedDocument : receives
    SemesterResult |o--o{ IssuedDocument : "shown on"
    Offering ||--o{ OutcomeItem : maps
    CourseOutcome ||--o{ OutcomeItem : "measured by"
    OutcomeItem ||--o{ OutcomeItemMark : gives
    Offering ||--o{ OutcomeAttainment : reaches
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-EXM-01, BR-29, SR-05 | ExamEvent; its dates in `aca.CalendarEvent`; `EXM.Event.Manage` |
| FR-EXM-02, BR-30 | ExamCommittee, ExamCommitteeMember with the rank and affiliation on the day of the appointment |
| FR-EXM-03, BR-31 | ExamCourse, ExamDuty; the proposal of `fac.OfferingTeacherDuty` |
| FR-EXM-04, BR-22, BR-33 | ExamEntryForm, ExamEntryCourse and their dues; the window in the calendar |
| FR-EXM-05 | AdmitCard, ExamBar; the other reasons are computed |
| FR-EXM-06 | ExamSlot, ExamSitting, ExamHall; ExamEvent.RoutinePublishedAt |
| FR-EXM-07, BR-34 | ExamEntryCourse.MakeUpSittingId, ExamSlot.IsMakeUp; `EXM.MakeUpDaysMin` and `EXM.MakeUpDaysMax` |
| FR-EXM-08 | ExamHall, SeatAllocation; ExamEvent.SeatPlanPublishedAt |
| FR-EXM-09, BR-17 | SeatAllocation for the sheet; ExamEntryCourse.IsAbsent |
| FR-EXM-10 | InvigilationDuty |
| FR-EXM-11 | MarkScheme, MarkSchemeVersion and MarkSchemeComponent (ACA1) |
| FR-EXM-12, BR-13, BR-14, BR-16 | InCourseAssessment, InCourseMark, MakeUpTest; the four parameters of the class tests; `sec.ImportBatch` for the Excel import |
| FR-EXM-13, BR-31 | ExaminerMark, ThirdExaminerCase |
| FR-EXM-14, BR-15 | StudentWorkDuty, StudentWorkMark; the duty VivaExaminer |
| FR-EXM-15, BR-32 | ResultSheet, TabulationCheck, MarkQuery; computed until published |
| FR-EXM-16 | ResultSheet; CourseResult and SemesterResult are written by the publication |
| FR-EXM-17 | CourseResult.Status |
| FR-EXM-18, BR-18 | CourseResult.IsReplaced |
| FR-EXM-19, BR-19, BR-20 | computed from CourseResult and ExamEntryCourse |
| FR-EXM-20, BR-21 | ExamEvent with the type Special; the list is computed from CourseResult |
| FR-EXM-21 | ExamCourse.IsSeparatePaper; `aca.CourseEquivalence` |
| FR-EXM-22 | the versions of CourseResult and SemesterResult with Reason and ApprovalRecordId |
| FR-EXM-23, BR-36 | RescrutinyRequest |
| FR-EXM-24, BR-35 | UnfairMeansCase |
| FR-EXM-25, FR-WEB-09 | IssuedDocument; the sheets, gazette and lists are made from CourseResult and SemesterResult |
| FR-EXM-26 | GradingScale, GradingScaleGrade; the two scale columns of CourseResult |
| FR-EXM-27, BR-26 | SemesterResult.Cgpa and CourseResult.TotalMarks; the list of graduates comes with STU2 |
| FR-EXM-28 | OutcomeItem, OutcomeItemMark, OutcomeAttainment |
| FR-EXM-29 | the notification events of SEC1; no new table |
| FR-EXM-30, Section 12.1 | entry and card status: ExamEntryForm, AdmitCard; duties and submission: ExamDuty, ExaminerMark.SubmittedAt; third examiners: ThirdExaminerCase; backlog: the indexes of CourseResult; withheld, unfair means, re-scrutiny: their Status, Effect and Outcome; the 30 days: ResultSheet |
| BR-41 to BR-43 | the approval columns; the versions; the check constraints `..._NotOwnApproval` and the rules under ExamDuty |
| FR-SEC-14 (IMPORT-3) | ImportBatchId of CourseResult and SemesterResult; CgpaDifference for the list that the Controller settles |
| FR-FAC-02, FR-FAC-06 | the last published ResultSheet of a guest; the duties and memberships limit an external account |
| Section 11.1 | Of the 20 examination entities, the mark scheme component is in ACA1 and the attendance scale comes with ACA2. The eligibility hold is ExamBar, and the final mark per examiner is ExaminerMark |

## Open points for the product owner

Approving EXM1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **An unfair-means case that is not proven** (Q-58). BR-35 lists four effects, and none of them clears the student. Proposed: a fifth, "Not proven", also with the reference of the decision. It releases the
   result as marked.
2. **Two marks that differ in a paper with two parts** (Q-59). Proposed: Part A and Part B are compared one by one, each against its own half of the maximum, because each has its own examiners.
3. **Retake of a project, thesis, internship or viva voce course** (Q-60). BR-19 speaks only of theory and sessional courses. Proposed: the student is marked again in every component, and nothing carries forward.
   The attempts count as for other courses.
4. **Who gives the mark of a viva voce course** (Q-61). BR-15 says the Examination Committee. Proposed: each committee member who takes part enters a whole mark (duty VivaExaminer), and the average counts.
5. **Marks per question for course outcomes** (Q-62). FR-EXM-28 maps questions to outcomes, but examiners enter only one mark per script. Proposed: the course teacher, as the first examiner, may also enter the marks
   per mapped question. They serve only the attainment and never change a grade. An outcome without them is computed from the tests and components.
6. **Who examines the script of a retake student.** The students of one paper may have different first examiners per section. Proposed: the system puts each retake or improvement script in the section with the fewest
   scripts, and the committee chairman may change it before the marking starts.
7. **Two marks after an improvement that are equal.** Proposed: the first attempt stays and the improvement is marked (R). It still uses up its credits of the 20-credit limit.
8. **A withheld course in the GPA.** Proposed: the GPA and CGPA of that semester stay empty (Pending) until the course has a grade, and are then published as a new version. Until then the promotion check waits. An Incomplete
   project does not hold them back, because its credits count in the second semester (ACA1, open point 2).
9. **Roles that the requirements do not name.** Proposed as in "Permissions": the Department Chairman records the committee, the examination office staff prepare the routine and seats, and only the Controller publishes.
10. **Order of the work.** The migration of EXM1 needs ACA2, FAC2 and FIN1 first. Proposed: you may approve EXM1 now; if ACA2 or FIN1 later need another column here, that becomes a new key, such as `EXM1a`.
11. **What a retake changes in the results** (Q-66). BR-18 leaves the replaced attempt out of GPA and CGPA, but does not say whether the published GPA of the old semester changes. Proposed: it does, as a new version with the new grade
    in place of the old one; the version from before stays in the history. The CGPA changes from the semester of the retake on.
12. **A retake after the mark scheme changed** (Q-67). A student carries 40 in-course marks of the old scheme, and the new paper has 50 marks instead of 60. Proposed: the mark of the paper is scaled to the maximum that it had in the
    first attempt, so that the total is again out of 100.
13. **One new course for two old ones** (Q-68). After a readmission, one course may be the equivalent of two old courses with F. Proposed: the student enters for both, sits the paper once, pays one fee, and the mark counts for both.
