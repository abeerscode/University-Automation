# Schema: Academic Management (ACA1)

- Status: Approved on 2026-12-21; built by the migration `ACA1_CurriculumCore`
- Requirements covered: FR-ACA-01 to FR-ACA-07, FR-ACA-10; BR-01 to BR-08; the mark schemes of FR-EXM-11 (BR-13 to
  BR-15); the curricula, batches and sections of FR-SEC-14; FR-SEC-16; SR-02, SR-03, SR-05, SR-25
- Depends on approved keys: SEC1. A curriculum is approved by the Academic Council for one department, which only the scope of
  SEC1a can express (Q-11). ACA1 can be built before SEC1a; the scope is then checked as soon as SEC1a is there
- Size: 21 tables (18 in `aca`, 3 in `exm`)
- Later keys of this module: ACA2 (registration, routine, attendance) and ACA3 get their own sections in this file

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as
  defined in `07-administration-security.md`. Every table below is audited, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`.
- Year and semester: `YearNo` is 1 to 4 and `SemesterNo` is 1 (January to June) or 2 (July to December) (BR-02).
- **Nothing is deleted (BR-42), with one exception.** The lines of a Draft (`aca.CurriculumCourse`, `aca.CoursePrerequisite`,
  `aca.CourseEquivalence` and the four outcome tables) may be removed, because a draft is no history yet. Their entities carry a marker,
  `IDraftLine`, and the interceptor that refuses deletes lets one go only while its curriculum version or equivalence table has the
  status Draft. Removed draft lines are not logged; the approval is.
- **Approved means fixed.** Once a curriculum version or an equivalence table is Approved, it and these lines never change. The
  outcomes are the exception (see "Tables: outcomes"). The Facade enforces this, and the tests of ACA1 prove it.
- **Two people at once (SR-12).** A change of a line also updates its curriculum version or equivalence table, so that an edit and
  an approval at the same moment are detected through the `RowVersion` of the parent.

## Tables: programs and courses

### aca.Program

Purpose: the degree program of a department. Requirements: FR-ACA-01, BR-01, BR-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DepartmentId | int | No | FK | aca.Department.Id | |
| Code | nvarchar(20) | No | UX | | short code for lists and file names, for example BSC-CSE |
| Name | nvarchar(200) | No | UX | | as printed on documents |
| IsActive | bit | No | | | default 1; a program is never deleted |

Indexes: `UX_Program_Code`, `UX_Program_Name`, `UX_Program_DepartmentId` (unique, where `IsActive = 1`; open point 1),
`IX_Program_DepartmentId`.
Check constraints: none.
Seed data (Section 2.1): BSC-CSE / B.Sc. (Engg.) in CSE; BBA / Bachelor of Business Administration (BBA);
BSC-CIVIL / B.Sc. (Engg.) in Civil Engineering; BA-ENG / B.A. (Honours) in English.

The other values that FR-ACA-01 names are already stored and are not repeated here: code, name and ID code in
`aca.Department`; seats, section size, credit load range and attendance thresholds as parameters per department
(`ADM.SeatsPerIntake`, `ACA.SectionSize`, `ACA.SemesterCreditsMin`, `ACA.SemesterCreditsMax`, `ACA.ProgramCreditsMin`,
`ACA.CollegiateThreshold`, `ACA.DisCollegiateThreshold`). The number of sections is the seats divided by the section size.

### aca.Course

Purpose: one course code of a department, the same in every curriculum version that uses it. Requirements: FR-ACA-02,
BR-05, SR-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DepartmentId | int | No | FK | aca.Department.Id | the department of the program that uses the code |
| Code | nvarchar(20) | No | UX | | for example CSE 1101 |

Indexes: `UX_Course_DepartmentId_Code` (unique).
Check constraints: none.
Seed data: none.

Title, credits and type can change from one version to the next under the same code, so they belong to
`aca.CurriculumCourse`. The code and the department are fixed once an Approved version uses the course, because approved
curricula and transcripts show them.

## Tables: curriculum

### aca.CurriculumVersion

Purpose: one curriculum of a program, fixed for the batches admitted under it. Requirements: FR-ACA-02, BR-05, BR-41,
FR-SEC-14. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ProgramId | int | No | FK | aca.Program.Id | |
| VersionNo | int | No | | | 1, 2, 3 ... per program |
| EffectiveFromYear | smallint | No | | | the first admission year that follows it |
| Status | nvarchar(30) | No | IX | | Draft, Approved, Withdrawn |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | the decision of the Academic Council, type CUR; required once Approved |
| SupersedesId | int | Yes | FK | aca.CurriculumVersion.Id | the version that this one replaces |
| WithdrawalReason | nvarchar(500) | Yes | | | required when Withdrawn |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a migrated version |

Indexes: `UX_CurriculumVersion_ProgramId_VersionNo` (unique), `UX_CurriculumVersion_Id_ProgramId` (unique constraint; `aca.Batch`
refers to it), `UX_CurriculumVersion_ProgramId_EffectiveFromYear` (unique,
where `Status = 'Approved'`), `UX_CurriculumVersion_SupersedesId` (unique, where
`SupersedesId IS NOT NULL AND Status = 'Approved'`), `IX_CurriculumVersion_Status`, `IX_CurriculumVersion_SupersedesId`,
`IX_CurriculumVersion_ApprovalRecordId`, `IX_CurriculumVersion_ImportBatchId`.
Check constraints: `CK_CurriculumVersion_Status`; `CK_CurriculumVersion_VersionNo`: `>= 1`;
`CK_CurriculumVersion_EffectiveFromYear`: `BETWEEN 2000 AND 2100`; `CK_CurriculumVersion_Approved`:
`Status <> 'Approved' OR ApprovalRecordId IS NOT NULL`; `CK_CurriculumVersion_Withdrawn`: `WithdrawalReason` is set only
when, and always when, the status is Withdrawn; `CK_CurriculumVersion_Supersedes`: `SupersedesId <> Id`.
Seed data: none. The curricula are imported (IMPORT-1) or entered.

- The version of a new batch is the Approved one with the latest `EffectiveFromYear` on or before the admission year.
- A version can be withdrawn only while no batch follows it. It stays readable.
- Before approval the Facade checks the credits per semester and in total (BR-06) against the parameters. The total is
  computed, not stored.
- The review that is due every 4 years (BR-05) is computed from the decision date of the approval record.

### aca.CurriculumCourse

Purpose: a course as one curriculum version defines it, in its year and semester. Requirements: FR-ACA-02, BR-05 to
BR-07, FR-EXM-17. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CurriculumVersionId | int | No | FK | aca.CurriculumVersion.Id | |
| CourseId | int | No | FK | aca.Course.Id | a course of the program's department; the Facade checks this |
| YearNo | tinyint | No | | | 1 to 4 |
| SemesterNo | tinyint | No | | | 1 or 2 |
| DurationSemesters | tinyint | No | | | default 1. 2: a project or thesis over two semesters, which starts in this one and is graded in the next (open point 2) |
| Title | nvarchar(200) | No | | | |
| Credits | decimal(4,1) | No | | | |
| CourseType | nvarchar(30) | No | FK | exm.MarkScheme | Theory, Sessional, ProjectThesis, Internship, VivaVoce. Denormalized: repeats the type of the mark scheme, because BR-07 makes it part of the curriculum and `CK_CurriculumCourse_Duration` needs it |
| MarkSchemeId | int | No | FK | exm.MarkScheme | composite key with CourseType, so the two types always agree; the Facade checks the department |

Indexes: `UX_CurriculumCourse_CurriculumVersionId_CourseId` (unique),
`IX_CurriculumCourse_CurriculumVersionId_YearNo_SemesterNo`, `IX_CurriculumCourse_CourseId`,
`IX_CurriculumCourse_MarkSchemeId_CourseType`.
Check constraints: `CK_CurriculumCourse_YearNo`: `BETWEEN 1 AND 4`; `CK_CurriculumCourse_SemesterNo`: `IN (1, 2)`;
`CK_CurriculumCourse_Credits`: `> 0`; `CK_CurriculumCourse_CourseType`; `CK_CurriculumCourse_Duration`:
`DurationSemesters = 1`, or `DurationSemesters = 2` with `CourseType = 'ProjectThesis'` and not in Year 4, Semester 2.
Seed data: none.

The weekly class time is computed from the credits and the type (BR-06).

### aca.CoursePrerequisite

Purpose: the courses to pass before another one. Requirements: FR-ACA-02, BR-08 (the flag of FR-ACA-16). Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | |
| RequiredCurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | in an earlier semester of the same version; the Facade checks this |

Indexes: `UX_CoursePrerequisite_CurriculumCourseId_RequiredCurriculumCourseId` (unique),
`IX_CoursePrerequisite_RequiredCurriculumCourseId`.
Check constraints: `CK_CoursePrerequisite_NotItself`: `CurriculumCourseId <> RequiredCurriculumCourseId`.
Seed data: none.

## Tables: outcomes

The outcomes are a Should item that is built after the curricula of the running batches are imported and approved. They can
therefore be added and edited after the approval of the version, until EXM1 has computed an attainment with them
(FR-EXM-28). After the approval they are never removed, only switched off, and every change is in the audit log.

### aca.ProgramObjective

Purpose: the program educational objectives of a version. Requirements: FR-ACA-03. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CurriculumVersionId | int | No | FK | aca.CurriculumVersion.Id | |
| ObjectiveNo | tinyint | No | | | shown as PEO1, PEO2 ... |
| Description | nvarchar(1000) | No | | | |
| IsActive | bit | No | | | default 1; off instead of removed |

Indexes: `UX_ProgramObjective_CurriculumVersionId_ObjectiveNo` (unique).
Check constraints: `CK_ProgramObjective_ObjectiveNo`: `>= 1`.
Seed data: none.

### aca.ProgramOutcome

Purpose: the program outcomes of a version. Requirements: FR-ACA-03, FR-ACA-19. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CurriculumVersionId | int | No | FK | aca.CurriculumVersion.Id | |
| OutcomeNo | tinyint | No | | | shown as PO1, PO2 ... |
| Title | nvarchar(200) | No | | | |
| Description | nvarchar(1000) | Yes | | | |
| IsActive | bit | No | | | default 1; off instead of removed |

Indexes: `UX_ProgramOutcome_CurriculumVersionId_OutcomeNo` (unique).
Check constraints: `CK_ProgramOutcome_OutcomeNo`: `>= 1`.
Seed data: none.

### aca.CourseOutcome

Purpose: the course outcomes of a course in a version. Requirements: FR-ACA-03, FR-EXM-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | |
| OutcomeNo | tinyint | No | | | shown as CO1, CO2 ... |
| Description | nvarchar(1000) | No | | | |
| IsActive | bit | No | | | default 1; off instead of removed |

Indexes: `UX_CourseOutcome_CurriculumCourseId_OutcomeNo` (unique).
Check constraints: `CK_CourseOutcome_OutcomeNo`: `>= 1`.
Seed data: none.

### aca.CourseOutcomeMap

Purpose: how strongly a course outcome supports a program outcome. Requirements: FR-ACA-03, FR-ACA-19. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CourseOutcomeId | int | No | FK | aca.CourseOutcome.Id | |
| ProgramOutcomeId | int | No | FK | aca.ProgramOutcome.Id | of the same curriculum version; the Facade checks this |
| Strength | tinyint | No | | | 1 to 3 |
| IsActive | bit | No | | | default 1; off instead of removed |

Indexes: `UX_CourseOutcomeMap_CourseOutcomeId_ProgramOutcomeId` (unique), `IX_CourseOutcomeMap_ProgramOutcomeId`.
Check constraints: `CK_CourseOutcomeMap_Strength`: `BETWEEN 1 AND 3`.
Seed data: none.

## Tables: equivalence

### aca.CurriculumEquivalence

Purpose: the approved equivalence table from one curriculum version to another of the same program. Requirements:
FR-ACA-04, UR-23, BR-24, BR-41, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OldCurriculumVersionId | int | No | FK | aca.CurriculumVersion.Id | |
| NewCurriculumVersionId | int | No | FK | aca.CurriculumVersion.Id | same program; the Facade checks this |
| VersionNo | int | No | | | 1, 2, 3 ... per pair; a correction is a new version |
| SupersedesId | int | Yes | FK | aca.CurriculumEquivalence.Id | the table that this one corrects |
| Status | nvarchar(30) | No | IX | | Draft, Approved, Superseded, Withdrawn (a draft that was given up) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type EQV; required once Approved |
| ApprovedBy | int | Yes | FK | sec.UserAccount.Id | the Chairman |
| ApprovedAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_CurriculumEquivalence_Version` (unique on OldCurriculumVersionId, NewCurriculumVersionId, VersionNo),
`UX_CurriculumEquivalence_Current` (unique on OldCurriculumVersionId, NewCurriculumVersionId, where `Status = 'Approved'`),
`UX_CurriculumEquivalence_SupersedesId` (unique, where `SupersedesId IS NOT NULL AND Status <> 'Withdrawn'`),
`IX_CurriculumEquivalence_SupersedesId`, `IX_CurriculumEquivalence_NewCurriculumVersionId`,
`IX_CurriculumEquivalence_Status`, `IX_CurriculumEquivalence_ApprovalRecordId`, `IX_CurriculumEquivalence_ApprovedBy`.
Check constraints: `CK_CurriculumEquivalence_Status`; `CK_CurriculumEquivalence_VersionNo`: `>= 1`;
`CK_CurriculumEquivalence_Pair`: `OldCurriculumVersionId <> NewCurriculumVersionId`; `CK_CurriculumEquivalence_Approved`: for
Approved and Superseded, `ApprovalRecordId`, `ApprovedBy` and `ApprovedAt` are all set, otherwise all null;
`CK_CurriculumEquivalence_NotOwnApproval`: `ApprovedBy <> CreatedBy` (BR-43).
Seed data: none.

### aca.CourseEquivalence

Purpose: one line of an equivalence table. Requirements: FR-ACA-04, FR-EXM-21. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CurriculumEquivalenceId | int | No | FK | aca.CurriculumEquivalence.Id | |
| OldCurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | a course of the old version; the Facade checks this |
| NewCurriculumCourseId | int | Yes | FK | aca.CurriculumCourse.Id | a course of the new version. Null: no equivalent, so the course is examined in its old form |

Indexes: `UX_CourseEquivalence_CurriculumEquivalenceId_OldCurriculumCourseId` (unique),
`IX_CourseEquivalence_OldCurriculumCourseId`, `IX_CourseEquivalence_NewCurriculumCourseId`.
Check constraints: none.
Seed data: none.

The Facade refuses the approval by anyone who entered or changed the table or one of its lines (`CreatedBy`, `UpdatedBy`;
BR-43). Both curriculum versions must be Approved first. It approves a table only when every course of the old version has a line, so that "no equivalent" is a decision and
never an omission. It proposes the lines whose course code is the same in both versions.

## Tables: mark schemes

They are in the schema `exm`, because Examinations own them, but a curriculum course refers to one (FR-ACA-02).

### exm.MarkScheme

Purpose: a kind of mark scheme of a department for a course type. Requirements: FR-EXM-11, BR-01, BR-13 to BR-15. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DepartmentId | int | No | FK | aca.Department.Id | |
| CourseType | nvarchar(30) | No | | | the values of `aca.CurriculumCourse` |
| Name | nvarchar(100) | No | | | for example Theory |
| IsActive | bit | No | | | default 1; off: not offered for new curricula |

Indexes: `UX_MarkScheme_DepartmentId_Name` (unique), `UX_MarkScheme_Id_CourseType` (unique constraint;
`aca.CurriculumCourse` refers to it), `IX_MarkScheme_DepartmentId_CourseType`.
Check constraints: `CK_MarkScheme_CourseType`.
Seed data: one scheme per department and course type, named as the type (20 rows).

### exm.MarkSchemeVersion

Purpose: the versions of a scheme, so that a change never touches earlier semesters. Requirements: FR-EXM-11, SR-03,
Section 13, NFR-DAT-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| MarkSchemeId | int | No | FK | exm.MarkScheme.Id | |
| VersionNo | int | No | | | 1, 2, 3 ... per scheme |
| EffectiveFrom | date | No | | | 1 January or 1 July: a change applies from the next semester |
| SupersedesId | int | Yes | FK | exm.MarkSchemeVersion.Id | a version with the same `EffectiveFrom` that this one replaces before it takes effect |
| IsCurrent | bit | No | | | 0 once replaced in that way. Denormalized: needed for the filtered unique index (SR-03, versioning pattern) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | the paper decision, where there is one (Section 13 names no body) |
| Reason | nvarchar(500) | Yes | | | |

Indexes: `UX_MarkSchemeVersion_MarkSchemeId_VersionNo` (unique), `UX_MarkSchemeVersion_MarkSchemeId_EffectiveFrom` (unique,
where `IsCurrent = 1`), `UX_MarkSchemeVersion_SupersedesId` (unique, where not null), `IX_MarkSchemeVersion_ApprovalRecordId`.
Check constraints: `CK_MarkSchemeVersion_VersionNo`: `>= 1`; `CK_MarkSchemeVersion_EffectiveFrom`: the day is 1 and the
month is 1 or 7.
Seed data: version 1 of each scheme, effective from 2000-01-01, so that it also covers the imported batches.

A saved version and its components never change, except that `IsCurrent` is cleared when a later version replaces it before
it takes effect. A change is always a new version. The Facade enforces this, and the tests of ACA1 prove it.

### exm.MarkSchemeComponent

Purpose: the parts of a version, which add up to 100 marks. Requirements: FR-EXM-11, FR-EXM-12, BR-12 to BR-15. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| MarkSchemeVersionId | int | No | FK | exm.MarkSchemeVersion.Id | |
| ComponentType | nvarchar(30) | No | | | Attendance, ContinuousAssessment, SemesterFinal, LabPerformance, FinalLabTest, VivaVoce, Report, Presentation |
| MaxMarks | decimal(5,2) | No | | | |
| SortOrder | tinyint | No | | | order on screens and tabulation sheets |

Indexes: `UX_MarkSchemeComponent_MarkSchemeVersionId_ComponentType` (unique).
Check constraints: `CK_MarkSchemeComponent_ComponentType`; `CK_MarkSchemeComponent_MaxMarks`: `> 0 AND <= 100`.
Seed data, for each department:

| Course type | Components and marks | Source |
|---|---|---|
| Theory | Attendance 10, ContinuousAssessment 30, SemesterFinal 60 | BR-13 |
| Sessional | Attendance 10, LabPerformance 40, FinalLabTest 30, VivaVoce 20 | BR-14 |
| ProjectThesis | Report 70, Presentation 30 | proposed, open point 3 |
| Internship | Report 60, Presentation 40 | proposed, open point 3 |
| VivaVoce | VivaVoce 100 | BR-15: the committee gives the whole mark |

The Facade checks that the components add up to 100, because the rule spans several rows. What a component type means is a
rule and not data: for example that a retake repeats only the semester-final part (BR-19), or that absence from the final
lab test gives F (BR-14).

## Tables: calendar

### aca.AcademicTerm

Purpose: one semester of the university. Requirements: FR-ACA-05, SR-05, BR-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CalendarYear | smallint | No | | | |
| SemesterNo | tinyint | No | | | 1 or 2 |
| PublishedAt | datetimeoffset(0) | Yes | | | null while the Registrar prepares the calendar. Only a published calendar drives the other modules and is shown to users |

Indexes: `UX_AcademicTerm_CalendarYear_SemesterNo` (unique).
Check constraints: `CK_AcademicTerm_CalendarYear`: `BETWEEN 2000 AND 2100`; `CK_AcademicTerm_SemesterNo`: `IN (1, 2)`.
Seed data: none.

The semester runs from 1 January to 30 June or from 1 July to 31 December, so these dates are not stored.

### aca.CalendarEvent

Purpose: the dates of the academic calendar, the only source of dates for every module. Requirements: FR-ACA-05, SR-05,
BR-09, BR-29, BR-32 to BR-34. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | |
| EventType | nvarchar(30) | No | | | see the list below |
| StartDate | date | No | IX | | |
| EndDate | date | No | | | the last day; the same as `StartDate` for a single day |
| Title | nvarchar(200) | Yes | | | the name of a holiday; null for the other types |
| CancelledAt | datetimeoffset(0) | Yes | | | set when a holiday is called off; the row stays |

Event types: Teaching, Registration, LateRegistration, LastRegistrationDay, AttendanceLock, ExamEntryForm,
LateExamEntryForm, PreparatoryLeave, ExaminationPeriod, MakeUpDays, ResultDue, SemesterFeeDue, ExaminationFeeDue, Holiday. EXM1 may add a window for the special examination (BR-21).

Indexes: `UX_CalendarEvent_AcademicTermId_EventType` (unique, where `EventType <> 'Holiday'`),
`UX_CalendarEvent_Holiday` (unique on AcademicTermId, StartDate, Title, where
`EventType = 'Holiday' AND CancelledAt IS NULL`),
`IX_CalendarEvent_AcademicTermId_StartDate`, `IX_CalendarEvent_StartDate`.
Check constraints: `CK_CalendarEvent_EventType`; `CK_CalendarEvent_EndDate`: `EndDate >= StartDate`;
`CK_CalendarEvent_SingleDay`: the start and the end are the same for LastRegistrationDay, AttendanceLock, ResultDue,
SemesterFeeDue and ExaminationFeeDue; `CK_CalendarEvent_Cancelled`: only a
Holiday has `CancelledAt`; `CK_CalendarEvent_Title`: `Title` is set only when, and always when, the event is a
Holiday.
Seed data: none.

- The Facade checks the order of the dates, and works out the registration windows from the start of teaching
  and the parameters of BR-09 (Q-34); without a start of teaching there are none. Before the calendar is published, every type
  except Holiday must be there.
- `ResultDue` may lie in the next semester, because results are due 30 days after the last examination (BR-32).
- Dates are changed in place until they have passed, and a holiday can be called off. The audit log keeps the old and the new
  dates.

### aca.WeeklyHoliday

Purpose: the days of the week without classes or office work, for every rule that counts working days. Requirements:
BR-09, BR-24, BR-36, FR-ACA-05. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DayOfWeek | nvarchar(30) | No | | | Sunday to Saturday |
| EffectiveFrom | date | No | | | |
| EffectiveTo | date | Yes | | | the last day it holds; null while it has no end |

Indexes: `UX_WeeklyHoliday_DayOfWeek_EffectiveFrom` (unique), `UX_WeeklyHoliday_Current` (unique on DayOfWeek, where
`EffectiveTo IS NULL`).
Check constraints: `CK_WeeklyHoliday_DayOfWeek`; `CK_WeeklyHoliday_EffectiveTo`: null or `>= EffectiveFrom`.
Seed data: Friday and Saturday, from 2000-01-01 (open point 4).

## Tables: batches, sections and rooms

### aca.Batch

Purpose: the students admitted to a program in one intake. Requirements: FR-ACA-06, BR-02, BR-03, BR-05, FR-SEC-14,
FR-SEC-16. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ProgramId | int | No | FK | aca.Program.Id | Denormalized: also follows from the curriculum version; needed for the unique index on the intake (BR-03) |
| AdmissionYear | smallint | No | IX | | |
| IntakeNo | tinyint | No | | | default 1 = January; the intake digit of the student ID (BR-04) |
| CurriculumVersionId | int | No | FK | aca.CurriculumVersion | composite key with ProgramId, so a batch can only follow a curriculum of its own program. The Approved version in force at admission; never changes |
| Seats | smallint | No | | | Denormalized: the parameter `ADM.SeatsPerIntake` as it was when the batch was made, because a later change must not touch an earlier intake (FR-ACA-06, SR-03) |
| ArchivedAt | datetimeoffset(0) | Yes | | | set when the records of a graduated batch are archived (FR-SEC-16). Nothing is deleted; lists leave the batch out unless asked |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a migrated batch |

Indexes: `UX_Batch_ProgramId_AdmissionYear_IntakeNo` (unique), `IX_Batch_AdmissionYear`, `IX_Batch_CurriculumVersionId_ProgramId`,
`IX_Batch_ImportBatchId`.
Check constraints: `CK_Batch_AdmissionYear`: `BETWEEN 2000 AND 2099`, because the student ID holds 2 digits of it;
`CK_Batch_IntakeNo`: `BETWEEN 1 AND 9`; `CK_Batch_Seats`: `BETWEEN 1 AND 999`, because the roll has 3 digits (BR-04).
Seed data: none.

- The year and semester of a batch in a term follow from the admission year and are not stored.
- A batch holds the seats, section size and curriculum of its intake from the moment it is made. While it exists, the Facade
  refuses a change of `ADM.SeatsPerIntake` or `ACA.SectionSize` that would take effect for the same intake, and the approval of
  a curriculum version whose `EffectiveFromYear` is not later than the newest batch of the program. Imported versions are
  excepted, because their batches are imported after them. Open point 5 says when a batch is made.

### aca.Section

Purpose: a home section of a batch. Requirements: FR-ACA-06, BR-03, FR-SEC-14. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| BatchId | int | No | FK | aca.Batch.Id | |
| Name | nvarchar(10) | No | | | A, B, C |
| Capacity | smallint | No | | | Denormalized: the parameter `ACA.SectionSize` as it was when the section was made (FR-ACA-06, SR-03). The overflow tolerance is read from its parameter |
| RollFrom | smallint | No | | | first roll placed here at admission, for example 41 |
| RollTo | smallint | No | | | last roll, for example 80 |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a migrated section |

Indexes: `UX_Section_BatchId_Name` (unique), `UX_Section_BatchId_RollFrom` (unique), `IX_Section_ImportBatchId`.
Check constraints: `CK_Section_Capacity`: `>= 1`; `CK_Section_Roll`: `RollFrom >= 1 AND RollTo >= RollFrom AND RollTo <= 999`.
Seed data: none.

The roll range only decides the first placement; STU1 keeps the section of each student and every move. The Facade checks
that the ranges of a batch do not overlap.

### aca.Room

Purpose: the room master that class routines and seat plans share. Requirements: FR-ACA-10, SR-02, A-09. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Building | nvarchar(100) | No | | | |
| Name | nvarchar(50) | No | | | name or number |
| RoomType | nvarchar(30) | No | IX | | Classroom, Laboratory, ExaminationHall |
| Capacity | smallint | No | | | |
| SeatRows | tinyint | Yes | | | required for an examination hall; also allowed for another room that is used for examinations |
| SeatColumns | tinyint | Yes | | | as `SeatRows` |
| IsActive | bit | No | | | default 1; a room is never deleted |

Indexes: `UX_Room_Building_Name` (unique), `IX_Room_RoomType_IsActive`.
Check constraints: `CK_Room_RoomType`; `CK_Room_Capacity`: `>= 1`; `CK_Room_Seats`:
`(SeatRows IS NULL AND SeatColumns IS NULL) OR (SeatRows IS NOT NULL AND SeatColumns IS NOT NULL AND SeatRows >= 1 AND SeatColumns >= 1)`;
`CK_Room_Hall`: `RoomType <> 'ExaminationHall' OR (SeatRows IS NOT NULL AND SeatColumns IS NOT NULL AND Capacity <=
CAST(SeatRows AS int) * CAST(SeatColumns AS int))`. The casts matter: without them a hall of more than 255 seats cannot be
saved. The tests of ACA1 save one.
Seed data: none.

## Tables: offerings

### aca.Offering

Purpose: a course taught to one section in one semester. Requirements: FR-ACA-07, SR-02, FR-EXM-11. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | |
| SectionId | int | No | FK | aca.Section.Id | |
| CurriculumCourseId | int | No | FK | aca.CurriculumCourse.Id | of the version that the batch follows; the Facade checks this |
| MarkSchemeVersionId | int | No | FK | exm.MarkSchemeVersion.Id | the version in force on the first day of the semester. Denormalized: kept as it was, so that a later change never touches this offering (SR-03, NFR-DAT-02) |
| Status | nvarchar(30) | No | | | Active, Cancelled |
| CancellationReason | nvarchar(500) | Yes | | | required when Cancelled |

Indexes: `UX_Offering_AcademicTermId_SectionId_CurriculumCourseId` (unique), `IX_Offering_SectionId`,
`IX_Offering_CurriculumCourseId`, `IX_Offering_MarkSchemeVersionId`.
Check constraints: `CK_Offering_Status`; `CK_Offering_Cancelled`: `CancellationReason` is set only when, and always when,
the status is Cancelled.
Seed data: none.

- The unique index makes the generation repeatable: a second run adds only what is missing and leaves manual changes as
  they are. A cancelled offering stays and can be set Active again.
- When a mark scheme gets a new version, the same transaction gives each offering of a semester that has not started the
  version in force on the first day of that semester. Offerings of a semester that has started keep theirs.
- A two-semester project or thesis has one offering in each of its semesters.
- Teachers are linked by FAC2 (by component type and not by component row, because an offering can move to a newer version), registrations and the routine by ACA2.

## Audit log (FR-SEC-07, FR-ACA-07)

Changes to these tables go to the audit log: Program, Course, CurriculumVersion, CurriculumCourse, ProgramObjective, ProgramOutcome,
CourseOutcome, CourseOutcomeMap, CurriculumEquivalence, CourseEquivalence, MarkScheme, MarkSchemeVersion, MarkSchemeComponent, AcademicTerm, CalendarEvent, WeeklyHoliday, Batch, Section, Room,
Offering. The imported rows of a file are logged as one entry per import.

## Permissions (seed of sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| ACA.Program.Manage | Registrar |
| ACA.Curriculum.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| ACA.Curriculum.Edit | DepartmentChairman, DepartmentCoordinator |
| ACA.Curriculum.Approve (records the decision of the Academic Council) | Registrar |
| ACA.Equivalence.Edit | DepartmentCoordinator (not the Chairman, who approves; BR-43) |
| ACA.Equivalence.Approve | DepartmentChairman |
| ACA.MarkScheme.Manage | DepartmentChairman |
| ACA.Calendar.Manage | Registrar |
| ACA.Batch.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| ACA.Batch.Manage | Registrar |
| ACA.Room.Manage | Registrar |
| ACA.Offering.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| ACA.Offering.Manage | DepartmentCoordinator, DepartmentChairman |

A department role acts only in its own department (SR-04). FR-ACA-05, UR-19, UR-23, UR-30 and Section 13 name the roles for the
calendar, the offerings, the equivalence and the mark schemes; the other rows are proposals (open point 6).

## Relationships

The `CreatedBy` and `UpdatedBy` links to `UserAccount` are left out.

```mermaid
erDiagram
    Department ||--o{ Program : runs
    Department ||--o{ Course : owns
    Department ||--o{ MarkScheme : defines
    Program ||--o{ CurriculumVersion : "has versions"
    ApprovalRecord |o--o{ CurriculumVersion : authorises
    CurriculumVersion |o--o{ CurriculumVersion : replaces
    CurriculumVersion ||--o{ CurriculumCourse : lists
    Course ||--o{ CurriculumCourse : "appears as"
    MarkScheme ||--o{ CurriculumCourse : "marked by"
    CurriculumCourse ||--o{ CoursePrerequisite : needs
    CurriculumCourse ||--o{ CoursePrerequisite : "needed for"

    CurriculumVersion ||--o{ ProgramObjective : has
    CurriculumVersion ||--o{ ProgramOutcome : has
    CurriculumCourse ||--o{ CourseOutcome : has
    CourseOutcome ||--o{ CourseOutcomeMap : supports
    ProgramOutcome ||--o{ CourseOutcomeMap : "supported by"

    CurriculumVersion ||--o{ CurriculumEquivalence : "old in"
    CurriculumVersion ||--o{ CurriculumEquivalence : "new in"
    ApprovalRecord |o--o{ CurriculumEquivalence : authorises
    CurriculumEquivalence |o--o{ CurriculumEquivalence : corrects
    CurriculumEquivalence ||--o{ CourseEquivalence : contains
    CurriculumCourse ||--o{ CourseEquivalence : "old course"
    CurriculumCourse |o--o{ CourseEquivalence : "new course"

    MarkScheme ||--o{ MarkSchemeVersion : "has versions"
    MarkSchemeVersion ||--o{ MarkSchemeComponent : "made of"
    MarkSchemeVersion |o--o| MarkSchemeVersion : replaces
    ApprovalRecord |o--o{ MarkSchemeVersion : authorises

    AcademicTerm ||--o{ CalendarEvent : has
    Program ||--o{ Batch : admits
    CurriculumVersion ||--o{ Batch : "followed by"
    Batch ||--o{ Section : "divided into"
    ImportBatch |o--o{ CurriculumVersion : migrated
    ImportBatch |o--o{ Batch : migrated
    ImportBatch |o--o{ Section : migrated

    AcademicTerm ||--o{ Offering : "taught in"
    Section ||--o{ Offering : attends
    CurriculumCourse ||--o{ Offering : "offered as"
    MarkSchemeVersion ||--o{ Offering : "marked by"
```

`Room` and `WeeklyHoliday` have no link yet: routines (ACA2) and seat plans (EXM1) refer to the rooms.

## Coverage

| Requirement | Served by |
|---|---|
| FR-ACA-01, BR-01 | Department (SEC1), Program, the parameters per department listed under `aca.Program` |
| FR-ACA-02, BR-05, BR-07 | CurriculumVersion, CurriculumCourse, CoursePrerequisite, Course, MarkScheme; Batch.CurriculumVersionId |
| FR-ACA-03 | ProgramObjective, ProgramOutcome, CourseOutcome, CourseOutcomeMap |
| FR-ACA-04 | CurriculumEquivalence, CourseEquivalence |
| FR-ACA-05, SR-05 | AcademicTerm, CalendarEvent, WeeklyHoliday |
| FR-ACA-06 | Batch, Section; a yearly job (open point 5); the rules under `aca.Batch` |
| FR-ACA-07 | Offering, the audit log |
| FR-ACA-10 | Room |
| BR-02 | Batch.AdmissionYear with `ACA.MaximumDurationYears`; the limits of YearNo and SemesterNo |
| BR-03 | Batch.Seats, Section.Capacity, RollFrom, RollTo; `ACA.SectionOverflowTolerance`. The moves of students come with STU1 |
| BR-04 | Department.IdCode, Batch.AdmissionYear, Batch.IntakeNo; the roll and the ID come with STU1 |
| BR-06 | CurriculumCourse.Credits with the three credit parameters; checked in the Facade before approval |
| BR-08 | CoursePrerequisite; the flag needs results (FR-ACA-16, ACA2 and EXM1) |
| BR-12 | not here: the attendance scale comes with ACA2 |
| FR-EXM-11, BR-13 to BR-15 | MarkScheme, MarkSchemeVersion, MarkSchemeComponent |
| FR-SEC-14 (IMPORT-1) | ImportBatchId of CurriculumVersion, Batch and Section. Courses and prerequisites follow their version |
| FR-SEC-16 | Batch.ArchivedAt |
| Section 11.1 | Of the 19 academic entities, 17 are here or in SEC1. Registration and attendance record come with ACA2 |
| Section 12.1 reports | None can be made from these tables alone: every academic report needs students (STU1, ACA2) |

## Open points for the product owner

Approving ACA1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **One program per department.** The student ID (BR-04) holds the department and not the program, so the rolls of two
   programs of one department would clash. Proposed: one active program per department; a second program needs a
   department entry with an ID code of its own.
2. **Project or thesis over two semesters** (FR-EXM-17). The specification does not say in which semester its credits count.
   Proposed: in the second one, where the grade is given; this also holds for the 15 to 25 credits of BR-06.
3. **Mark schemes without numbers.** BR-15 gives no marks for a project, thesis or internship. Proposed starting values:
   report 70 and presentation 30 for a project or thesis, report 60 and presentation 40 for an internship. Each
   Chairman can change them for a later semester.
4. **Working days.** Several rules count working days, but the weekly holidays are not stated. Proposed: Friday and
   Saturday, together with the holidays of the calendar.
5. **When is the new batch made?** FR-ACA-06 says "each year". Proposed: by a job on 1 January, or earlier when the
   Registrar makes it on screen or the admission closure needs it. From then on its seats, section size and curriculum are
   fixed, and a later change counts from the next intake. Without an approved curriculum no batch is made, and the Registrar
   is told why.
6. **Who maintains programs, batches and rooms, and who records the approval of a curriculum** is not stated. Proposed: the
   Registrar, so that the department that writes a curriculum does not confirm it itself (BR-43).
7. **Old curricula without a reference.** FR-ACA-02 asks for the approval reference of every version, also an imported one.
   Proposed: no exception. If the paper of an old curriculum cannot be found, the Academic Council confirms it with a new
   reference before the import.
8. **One old course, one new course.** An equivalence line maps an old course to at most one new course; two old courses may
   map to the same new one. Say so if one old course can be replaced by two new ones together.
9. **Fee due dates.** FR-ACA-05 names them without a list. Proposed: one date per semester for the semester fee and one for
   the examination fee. Other fees are due a number of days after their cause, which FIN1 settles.
