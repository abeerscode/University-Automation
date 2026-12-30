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

## ACA2: registration, class routine and attendance

- Status: Approved on 2026-12-30; built by the migration `ACA2_RegistrationAttendance`
- Requirements covered: FR-ACA-08, FR-ACA-09, FR-ACA-11 to FR-ACA-18; BR-06 (class lengths), BR-08 to BR-12, BR-41 to BR-43; the "Attendance marks
  scale" of Section 13; SR-03, SR-04, SR-07, SR-11, SR-12, SR-15; UR-07, UR-08, UR-11, UR-16, UR-19, UR-20, UR-22, UR-23
- Depends on approved keys: SEC1, ACA1, FAC1, STU1. No table of FAC2 or FIN1 is needed, so the migration can be made at once
- **Built with other keys:** who teaches an offering comes from FAC2, so the routine and attendance pages need FAC2. The dues come from FIN1, which adds
  three columns here: the semester fee and the late fine to `aca.Registration`, the non-collegiate fine to `aca.AttendanceStanding`. Until then no
  registration can be confirmed, so FR-ACA-08 is finished with FIN1
- Size: 14 new tables, new seed rows (14 permissions with their matrix rows, the class periods and the attendance scale of each department). One
  existing table changes: `aca.Offering` gets one more unique constraint, and no new column (see `aca.RegistrationCourse`)

How it works:

1. **Opening.** On the first day of the registration window a background job (SR-15) makes a Provisional registration, with one line per active theory,
   sessional, project, internship or viva offering of the section, for every Active student whose batch is in Year 1 to 4. A second run adds
   only what is missing. A student who becomes Active later gets the registration in that same step (admission closure, readmission, return).
2. **Registering.** The student submits the registration in the portal. This is refused while an earlier due is overdue, with the reason (BR-09, UR-11).
   A submission in the late window is marked late and gets the late fine once. It becomes Confirmed when the dues of
   the registration are paid **and** no earlier due is overdue at that moment. If an old due became overdue in between, the confirmation waits until that one is paid too, up to the last
   registration day (open point 1).
3. **The last registration day.** Every registration that is not Confirmed by then is unregistered: the student is in the Registrar's list (FR-ACA-09), and
   leaves the class lists. Nothing is stored for that; the list is computed.
4. **The routine** of a section and semester is a set of weekly slots. It is prepared, checked for clashes, and published. A later change ends one slot and
   starts another, so the routine of any past day can still be shown.
5. **Classes.** The routine and the holidays say which classes are due on a day. A row in `aca.ClassSession` is made when the teacher records the attendance,
   cancels the class, or plans a make-up class. A due class without a row is "attendance not yet recorded" (UI-29).
6. **Percentages** are computed from the attendance records at every request. They are stored once, when the standing is fixed at the attendance lock (FR-ACA-14).
7. **Course types.** Only theory and sessional courses have classes, attendance and a routine here (BR-11). A project, thesis, internship or viva voce course
   is a line of the registration only.

### Tables of ACA2

All tables are audited (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `RowVersion`), and all foreign keys are `ON DELETE NO ACTION`. No row is ever
deleted (BR-42); a row that no longer counts is ended or cancelled. Times of day are `time(0)`.

**Two people at once** (SR-12). A change of a registration line writes its registration, a change of a slot writes its routine, and a change of an attendance
record writes its class, so the `RowVersion` of the parent finds a second person who changes the same thing.

### Registration

#### aca.Registration (new)

Purpose: the registration of a student for a semester. Requirements: FR-ACA-08, FR-ACA-09, FR-STU-04, BR-09, SR-07, SR-11. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | |
| SectionId | int | No | FK | aca.Section.Id | the section in this semester; the batch, the year and the curriculum follow from it. Kept here because the student may belong to another section in a later semester. A section change in the semester also changes it |
| Status | nvarchar(30) | No | IX | | Provisional, Submitted, Confirmed, Cancelled |
| SubmittedAt | datetimeoffset(0) | Yes | | | when the student submitted it |
| IsLate | bit | No | | | default 0. Denormalized: the calendar as it was on that day decided the late fine (BR-39, FR-FIN-14) |
| ConfirmedAt | datetimeoffset(0) | Yes | | | |
| CancelledAt | datetimeoffset(0) | Yes | | | readmission, withdrawal, suspension or another status that ends the enrolment |
| CancellationReason | nvarchar(500) | Yes | | | |

Indexes: `UX_Registration_StudentId_AcademicTermId` (unique, where `Status <> 'Cancelled'`), `UX_Registration_Id_AcademicTermId` (unique constraint; the
lines refer to it), `IX_Registration_StudentId`, `IX_Registration_AcademicTermId_Status` (the unregistered students), `IX_Registration_SectionId_AcademicTermId` (the section lists).
Check constraints: `CK_Registration_Status`; `CK_Registration_Submitted`: `(Status <> 'Provisional' OR SubmittedAt IS NULL) AND (Status NOT IN ('Submitted',
'Confirmed') OR SubmittedAt IS NOT NULL)`; `CK_Registration_Confirmed`: `(Status <> 'Confirmed' OR ConfirmedAt IS NOT NULL) AND (Status NOT IN
('Provisional', 'Submitted') OR ConfirmedAt IS NULL)`; `CK_Registration_Late`: `IsLate = 0 OR SubmittedAt IS NOT NULL`; `CK_Registration_Cancelled`:
`CancelledAt` and `CancellationReason` are both set when the status is Cancelled, and both null otherwise.
Seed data: none.

- FIN1 adds `SemesterFeeDueId` and `LateFineDueId`, both to `fin.Due`.
- **Back in the same semester.** When a student returns to Active in a semester whose registration was cancelled (a short suspension, or a wrong status that is taken back), the same row is
  restored: `CancelledAt` and `CancellationReason` are cleared, and the old status follows from `ConfirmedAt` and `SubmittedAt`. The attendance and the excused days are therefore still there, and nobody
  has to register again after day 10. The audit log keeps the cancellation. A readmission into another section in the same semester gets a new row instead (open point 12).
- A student with only retake courses left after Year 4 gets no registration (BR-22, BR-33).
- Cancelling also cancels the unpaid dues (FR-FIN-04) in the same transaction. It never touches the attendance that was recorded.

#### aca.RegistrationCourse (new)

Purpose: one course of a registration, which is the student's place in the class list. Requirements: FR-ACA-08, FR-ACA-12, FR-FAC-07, BR-09, Section 12.1. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| RegistrationId | int | No | FK | aca.Registration | composite key with AcademicTermId |
| AcademicTermId | int | No | FK | aca.Registration, aca.Offering | Denormalized: part of both composite keys, so that a registration lists only offerings of its own semester |
| OfferingId | int | No | FK | aca.Offering | composite key with AcademicTermId |
| RemovedAt | datetimeoffset(0) | Yes | | | the offering was cancelled (Q-39), or the student moved to another section |
| RemovalReason | nvarchar(500) | Yes | | | |

Indexes: `UX_RegistrationCourse_RegistrationId_OfferingId` (unique): one line per offering, so nobody is twice in a class list, `UX_RegistrationCourse_Id_OfferingId`
(unique constraint; the attendance refers to it), `IX_RegistrationCourse_RegistrationId_AcademicTermId`, `IX_RegistrationCourse_OfferingId_AcademicTermId` (the class list).
Check constraints: `CK_RegistrationCourse_Removed`: `RemovedAt` and `RemovalReason` are both null or both set.
Seed data: none.

- The composite key to the offering needs one more unique constraint on an existing table: `UX_Offering_Id_AcademicTermId`. It changes no column and refuses no row,
  because `Id` alone is already unique.
- **A section change in the semester** ends the lines of the old section and adds those of the new one, in the transaction of the placement (STU1). The
  classes that the student had in the old section still count for the same course (open point 13).
- **A line comes back.** When the student moves back, or a cancelled offering becomes Active again, the old line is opened again (`RemovedAt` and `RemovalReason` are cleared, and the audit log keeps them).
- **The Facade checks** that a registration has at most one current line per `CurriculumCourseId`, and that the offering of a current line belongs to `Registration.SectionId`.
- **A changed offering** (Q-39). Cancelling an offering ends its current lines and its routine slots and cancels its Planned make-up classes in one transaction. An offering that is added or set Active again after the opening gets
  the missing lines in the same way.
- The student does not choose courses (BR-05), so the page shows the lines and offers no change.
- **Prerequisites** (BR-08, FR-ACA-16) are compared with the results at every request. The flag is never stored and never blocks. Without results (EXM1) no
  course is known as passed or failed, so the flag is built with EXM1.

### Class periods and routine

#### aca.ClassPeriodSet (new)

Purpose: the versions of the class periods of a department. Requirements: FR-ACA-11, SR-03 (class timing), BR-01. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DepartmentId | int | No | FK | aca.Department.Id | |
| VersionNo | int | No | | | 1, 2, 3 ... per department |
| EffectiveFrom | date | No | | | 1 January or 1 July: a change applies from the next semester |
| SupersedesId | int | Yes | FK | aca.ClassPeriodSet.Id | a version with the same `EffectiveFrom` that this one replaces before it takes effect |
| IsCurrent | bit | No | | | 0 once replaced in that way. Denormalized: needed for the filtered unique index (versioning pattern) |
| Reason | nvarchar(500) | Yes | | | required after version 1; the Facade checks this |

Indexes: `UX_ClassPeriodSet_DepartmentId_VersionNo` (unique), `UX_ClassPeriodSet_DepartmentId_EffectiveFrom` (unique, where `IsCurrent = 1`),
`UX_ClassPeriodSet_SupersedesId` (unique, where not null).
Check constraints: `CK_ClassPeriodSet_VersionNo`: `>= 1`; `CK_ClassPeriodSet_EffectiveFrom`: the day is 1 and the month is 1 or 7.
Seed data: version 1 for each of the four departments, effective from 2000-01-01.

#### aca.ClassPeriod (new)

Purpose: one period of a set. Requirements: FR-ACA-11, BR-06. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ClassPeriodSetId | int | No | FK | aca.ClassPeriodSet.Id | |
| PeriodType | nvarchar(30) | No | | | Theory (60 minutes) or Sessional (90 minutes) |
| PeriodNo | tinyint | No | | | 1, 2, 3 ... per type, in the order of the day |
| StartTime | time(0) | No | | | |
| EndTime | time(0) | No | | | |

Indexes: `UX_ClassPeriod_ClassPeriodSetId_PeriodType_PeriodNo` (unique).
Check constraints: `CK_ClassPeriod_PeriodType`; `CK_ClassPeriod_PeriodNo`: `>= 1`; `CK_ClassPeriod_Length`: `EndTime > StartTime AND DATEDIFF(minute, StartTime, EndTime) =
CASE PeriodType WHEN 'Theory' THEN 60 ELSE 90 END` (BR-06).
Seed data: for each of the four sets, eight theory periods (08:00 to 13:00 and 14:00 to 17:00, each 60 minutes) and five sessional ones (08:00, 09:30, 11:00, 14:00 and 15:30,
each 90 minutes): 52 rows (open point 5).

A set that a routine slot of the coming semester already uses can be replaced only together with the routine: the page lists those slots, and saving is refused until the department has taken them out of the routine.

The Facade checks that the periods of one type do not overlap. A theory and a sessional period may overlap, because a section has only one of them at a time.

#### aca.ClassRoutine (new)

Purpose: the class routine of a section for a semester, with its publication. Requirements: FR-ACA-11, UR-19. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | |
| SectionId | int | No | FK | aca.Section.Id | |
| PublishedAt | datetimeoffset(0) | Yes | | | null while the department prepares it; students and teachers see only a published routine |
| PublishedBy | int | Yes | FK | sec.UserAccount.Id | |

Indexes: `UX_ClassRoutine_AcademicTermId_SectionId` (unique), `UX_ClassRoutine_Id_AcademicTermId` (unique constraint; the slots refer to it), `IX_ClassRoutine_SectionId`,
`IX_ClassRoutine_PublishedBy`.
Check constraints: `CK_ClassRoutine_Published`: `PublishedAt` and `PublishedBy` are both null or both set.
Seed data: none.

#### aca.RoutineSlot (new)

Purpose: one weekly class: offering, teacher, room, day and time. Requirements: FR-ACA-11, FR-ACA-18, FR-ACA-12, Section 12.1. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ClassRoutineId | int | No | FK | aca.ClassRoutine | composite key with AcademicTermId |
| AcademicTermId | int | No | FK | aca.ClassRoutine, aca.Offering | Denormalized: part of both composite keys, so that a routine holds only offerings of its own semester |
| OfferingId | int | No | FK | aca.Offering | composite key with AcademicTermId |
| FacultyId | int | No | FK | fac.Faculty.Id | a teacher of this offering (FAC2) |
| RoomId | int | No | FK | aca.Room.Id | |
| DayOfWeek | nvarchar(30) | No | | | Sunday to Saturday |
| FirstPeriodId | int | No | FK | aca.ClassPeriod.Id | |
| LastPeriodId | int | No | FK | aca.ClassPeriod.Id | the same as the first for a class of one period |
| EffectiveFrom | date | No | | | the first day it holds |
| EffectiveTo | date | Yes | | | the last day it holds; null: until the end of teaching |
| CancelledAt | datetimeoffset(0) | Yes | | | taken out before it held for any class, so it counts for no day |

Indexes: `UX_RoutineSlot_Id_OfferingId` (unique constraint; the classes refer to it), `IX_RoutineSlot_ClassRoutineId_AcademicTermId`, `IX_RoutineSlot_OfferingId_AcademicTermId`,
`IX_RoutineSlot_AcademicTermId_DayOfWeek` (the clash check), `IX_RoutineSlot_FacultyId_AcademicTermId`, `IX_RoutineSlot_RoomId_AcademicTermId`, `IX_RoutineSlot_FirstPeriodId`, `IX_RoutineSlot_LastPeriodId`.
Check constraints: `CK_RoutineSlot_DayOfWeek`; `CK_RoutineSlot_EffectiveTo`: null or `>= EffectiveFrom`.
Seed data: none.

- **The Facade checks** that the section of the offering is the section of the routine, that the course is theory or sessional and the periods are of that type, that both periods
  belong to the set of the section's department in force in the semester, in their order, and that the days lie within the teaching period.
- **Clashes** (FR-ACA-11): two slots of the whole university on the same day of the week, with overlapping times and overlapping dates, and the same teacher, room or section. They are
  compared by time and not by period, because departments may have different periods. The page warns and names both classes. It does not refuse (open point 6).
- **A change after publishing** ends the slot (`EffectiveTo`) and adds a new one from a chosen day, today or later. The students of the section and the teachers concerned are told (FR-ACA-18).
- When a teacher is reassigned (FAC2), the successor takes over the slots of the offering from that day in the same transaction.

### Classes and attendance

#### aca.ClassSession (new)

Purpose: one class on one day: held, cancelled or planned as a make-up. Requirements: FR-ACA-12, BR-10, UR-16. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OfferingId | int | No | FK | aca.Offering.Id | |
| RoutineSlotId | int | Yes | FK | aca.RoutineSlot | composite key with OfferingId. Null for a make-up class |
| MakesUpForId | int | Yes | FK | aca.ClassSession | composite key with OfferingId: the cancelled class that this one replaces, where there is one |
| ClassDate | date | No | | | |
| StartTime | time(0) | No | | | from the slot, or chosen for a make-up. Kept because a make-up class has no slot |
| EndTime | time(0) | No | | | |
| RoomId | int | No | FK | aca.Room.Id | |
| FacultyId | int | No | FK | fac.Faculty.Id | who holds the class (Q-47) |
| Status | nvarchar(30) | No | | | Planned (only a make-up class), Held, Cancelled |
| CancellationReason | nvarchar(500) | Yes | | | |
| RecordedAt | datetimeoffset(0) | Yes | | | when the class was first saved as Held or Cancelled. The 3 days count from here (open point 3) |

Indexes: `UX_ClassSession_RoutineSlotId_ClassDate` (unique, where `RoutineSlotId IS NOT NULL`): a class is recorded once; `UX_ClassSession_OfferingId_ClassDate_StartTime` (unique, where
`RoutineSlotId IS NULL AND Status <> 'Cancelled'`); `UX_ClassSession_Id_OfferingId` (unique constraint; the records refer to it); `UX_ClassSession_MakesUpForId` (unique, where `MakesUpForId IS NOT NULL
AND Status <> 'Cancelled'`); `IX_ClassSession_OfferingId_ClassDate`, `IX_ClassSession_RoutineSlotId_OfferingId`, `IX_ClassSession_MakesUpForId_OfferingId`, `IX_ClassSession_ClassDate_RoomId`,
`IX_ClassSession_RoomId`, `IX_ClassSession_FacultyId_ClassDate`.
Check constraints: `CK_ClassSession_Status`; `CK_ClassSession_Planned`: `Status <> 'Planned' OR RoutineSlotId IS NULL`; `CK_ClassSession_MakeUp`: `MakesUpForId IS NULL OR (RoutineSlotId IS NULL AND
MakesUpForId <> Id)`; `CK_ClassSession_Times`: `EndTime > StartTime`; `CK_ClassSession_Cancelled`: `CancellationReason` is set only when, and always when, the status is Cancelled;
`CK_ClassSession_Recorded`: `(Status = 'Planned' AND RecordedAt IS NULL) OR (Status <> 'Planned' AND RecordedAt IS NOT NULL)`.
Seed data: none.

- Only a Held class counts in the percentage. A cancelled one does not, a make-up one does when it is held (BR-10).
- A make-up class lies within the teaching period and before the attendance lock. It may be on a weekly holiday (Friday or Saturday), but not on a holiday of the calendar (open point 13). The page warns about the same clashes as the routine.
- The Facade refuses a class in the future as Held, a class on a holiday of the calendar, and every entry after the attendance lock (FR-ACA-12).

#### aca.AttendanceRecord (new)

Purpose: whether a student was in a class. Requirements: FR-ACA-12, FR-ACA-14, BR-10. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ClassSessionId | int | No | FK | aca.ClassSession | composite key with OfferingId |
| RegistrationCourseId | int | No | FK | aca.RegistrationCourse | composite key with OfferingId |
| OfferingId | int | No | FK | aca.ClassSession, aca.RegistrationCourse | Denormalized: part of both composite keys, so that only a student of the class list can be recorded |
| Status | nvarchar(30) | No | | | Present, Absent, Late. Late counts as present |

Indexes: `UX_AttendanceRecord_ClassSessionId_RegistrationCourseId` (unique), `IX_AttendanceRecord_ClassSessionId_OfferingId`, `IX_AttendanceRecord_RegistrationCourseId_OfferingId` (with Status included; the
percentages).
Check constraints: `CK_AttendanceRecord_Status`.
Seed data: none.

- The first save writes a row for every student of the class list. The list holds the current lines of registrations that are not cancelled; after the last registration day only those that are
  Confirmed (FR-ACA-09, open point 2).
- A student who joined the class list later has no rows for the earlier classes, and those do not count (open point 13).
- **Excused** is not a status here. An Absent record on a day of an approved `aca.ExcusedAbsence` is left out of the percentage, whether the approval came before or after the class. A student who came
  to a class on such a day is counted as present.
- About 600,000 rows are added per semester with 2,000 students.

#### aca.ClassSessionCorrection (new)

Purpose: the reason for a change after the 3 days. Requirements: FR-ACA-12, FR-SEC-07, BR-42. Audited: yes (`CreatedBy` is the Chairman).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ClassSessionId | int | No | FK | aca.ClassSession.Id | |
| Reason | nvarchar(500) | No | | | |

Indexes: `IX_ClassSessionCorrection_ClassSessionId`.
Check constraints: none.
Seed data: none.

It is saved in the same transaction as the change of the class or its records. The old and new values are in the audit log. Rows are never changed.

#### aca.ExcusedAbsence (new)

Purpose: days on which a student is excused on a medical certificate. Requirements: FR-ACA-13, BR-10, BR-41, BR-43, UR-20, UR-23. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| RegistrationId | int | No | FK | aca.Registration.Id | gives the student and the semester |
| FromDate | date | No | | | |
| ToDate | date | No | | | the last day |
| CertificateDocumentId | int | No | FK | sec.UploadedDocument.Id | category MedicalCertificate |
| EndorsedBy | nvarchar(200) | No | | | name of the university medical officer who endorsed the certificate (BR-10) |
| EndorsedOn | date | No | | | |
| Status | nvarchar(30) | No | IX | | Requested, Approved, Refused, Withdrawn (by the Coordinator before the decision), Revoked (a wrong approval) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type EXA; required once Approved (BR-41) |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | the Chairman |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |
| RevokedBy | int | Yes | FK | sec.UserAccount.Id | the Chairman |
| RevokedAt | datetimeoffset(0) | Yes | | | |
| RevocationReason | nvarchar(500) | Yes | | | |
| CorrectsId | int | Yes | FK | aca.ExcusedAbsence.Id | the revoked row that this one replaces (BR-41, BR-42) |

Indexes: `UX_ExcusedAbsence_CorrectsId` (unique, where not null), `IX_ExcusedAbsence_RevokedBy`, `IX_ExcusedAbsence_RegistrationId`, `IX_ExcusedAbsence_Status`, `IX_ExcusedAbsence_CertificateDocumentId`, `IX_ExcusedAbsence_ApprovalRecordId`, `IX_ExcusedAbsence_DecidedBy`.
Check constraints: `CK_ExcusedAbsence_Status`; `CK_ExcusedAbsence_Dates`: `ToDate >= FromDate`; `CK_ExcusedAbsence_Decided`: `DecidedBy` and `DecidedAt` are both set for Approved, Refused and Revoked, and both null
otherwise; `CK_ExcusedAbsence_Approved`: `ApprovalRecordId` is set exactly when the status is Approved or Revoked; `CK_ExcusedAbsence_Revoked`: `RevokedBy`, `RevokedAt` and `RevocationReason` are all set when the status is Revoked, and all null otherwise; `CK_ExcusedAbsence_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`;
`CK_ExcusedAbsence_NotOwnApproval`: `DecidedBy IS NULL OR DecidedBy <> CreatedBy` (BR-43).
Seed data: none.

- **A wrong approval** is Revoked with a reason, and the right one is a new row that names it. Only rows that are Approved now count.
- The approved days of one registration do not overlap and together are at most `ACA.ExcusedAbsenceWeeks` times 7 calendar days (open point 7). The dates lie in the semester.
- Nothing is decided after the attendance lock, because the standing is fixed by then. The list of open requests shows the lock date.

### Attendance marks and standing

#### aca.AttendanceScale (new)

Purpose: the versions of the attendance marks scale of a department. Requirements: FR-ACA-15, BR-12, SR-03, Section 13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DepartmentId | int | No | FK | aca.Department.Id | |
| VersionNo | int | No | | | 1, 2, 3 ... per department |
| EffectiveFrom | date | No | | | 1 January or 1 July: a change applies from the next semester |
| MaximumMarks | decimal(5,2) | No | | | 10. A component with another maximum scales the marks of the bands to it (BR-12) |
| SupersedesId | int | Yes | FK | aca.AttendanceScale.Id | a version with the same `EffectiveFrom` that this one replaces before it takes effect |
| IsCurrent | bit | No | | | 0 once replaced in that way. Denormalized: needed for the filtered unique index (versioning pattern) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | the paper decision, where there is one |
| Reason | nvarchar(500) | Yes | | | required after version 1; the Facade checks this |

Indexes: `UX_AttendanceScale_DepartmentId_VersionNo` (unique), `UX_AttendanceScale_DepartmentId_EffectiveFrom` (unique, where `IsCurrent = 1`), `UX_AttendanceScale_SupersedesId` (unique, where not null),
`IX_AttendanceScale_ApprovalRecordId`.
Check constraints: `CK_AttendanceScale_VersionNo`: `>= 1`; `CK_AttendanceScale_EffectiveFrom`: the day is 1 and the month is 1 or 7; `CK_AttendanceScale_MaximumMarks`: `> 0 AND <= 100`.
Seed data: version 1 for each of the four departments, effective from 2000-01-01, maximum 10.

#### aca.AttendanceScaleBand (new)

Purpose: one band of a scale. Requirements: FR-ACA-15, BR-12. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AttendanceScaleId | int | No | FK | aca.AttendanceScale.Id | |
| LowerBound | decimal(5,2) | No | | | percentage, included. The band ends below the next higher bound, so no upper bound is stored |
| Marks | decimal(5,2) | No | | | out of `MaximumMarks` |

Indexes: `UX_AttendanceScaleBand_AttendanceScaleId_LowerBound` (unique).
Check constraints: `CK_AttendanceScaleBand_LowerBound`: `BETWEEN 0 AND 100`; `CK_AttendanceScaleBand_Marks`: `>= 0`.
Seed data: the eight bands of BR-12 for each of the four scales: 90 → 10, 85 → 9, 80 → 8, 75 → 7, 70 → 6, 65 → 5, 60 → 4, 0 → 0 (32 rows).

The Facade checks that one band starts at 0, that a higher bound never has fewer marks, and that no band has more than `MaximumMarks`. A version that has been used is never changed.

#### aca.AttendanceStanding (new)

Purpose: the standing of a student, fixed at the attendance lock. Requirements: FR-ACA-14, BR-11, FR-STU-09, SR-08, NFR-DAT-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| RegistrationId | int | No | UX | aca.Registration.Id | |
| AveragePercent | decimal(5,2) | Yes | | | Denormalized: fixed at the lock (FR-ACA-14). Null when no class counted in any course |
| Standing | nvarchar(30) | No | IX | | Collegiate, NonCollegiate, DisCollegiate, NotApplicable (no average: for example a semester with only a project, an internship or a viva voce). Denormalized, as above |
| CollegiateThreshold | decimal(5,2) | No | | | Denormalized: the parameter as it was in this semester (SR-03) |
| DisCollegiateThreshold | decimal(5,2) | No | | | as above |
| FixedAt | datetimeoffset(0) | No | | | |

Indexes: `UX_AttendanceStanding_RegistrationId`, `IX_AttendanceStanding_Standing`.
Check constraints: `CK_AttendanceStanding_AveragePercent`: null or `BETWEEN 0 AND 100`; `CK_AttendanceStanding_Thresholds`: `CollegiateThreshold >= 75 AND CollegiateThreshold <= 100 AND DisCollegiateThreshold >= 0 AND DisCollegiateThreshold < CollegiateThreshold`;
`CK_AttendanceStanding_Standing`: `(Standing = 'NotApplicable' AND AveragePercent IS NULL) OR (AveragePercent IS NOT NULL AND ((Standing = 'Collegiate' AND AveragePercent >= CollegiateThreshold) OR (Standing = 'NonCollegiate' AND AveragePercent >=
DisCollegiateThreshold AND AveragePercent < CollegiateThreshold) OR (Standing = 'DisCollegiate' AND AveragePercent < DisCollegiateThreshold)))`.
Seed data: none.

- FIN1 adds `FineDueId`, the due of the non-collegiate fine.
- A background job fixes the standings on the day after the lock, for every Confirmed registration, together with `aca.CourseAttendance` and the fine dues, one section per transaction. A second run
  adds only what is missing. The dis-collegiate students of FR-STU-09 are these rows.
- During the semester the same calculation runs at every request, and nothing is stored.

#### aca.CourseAttendance (new)

Purpose: the attendance of a student in one course and its marks, fixed at the lock and passed to Examinations. Requirements: FR-ACA-14, FR-ACA-15, BR-12, NFR-DAT-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AttendanceStandingId | int | No | FK | aca.AttendanceStanding.Id | Denormalized: also follows from the registration of the line; kept so that the courses of a standing are read directly. The Facade checks that both belong to the same registration |
| RegistrationCourseId | int | No | UX | aca.RegistrationCourse.Id | the current line of the course |
| ClassesCounted | smallint | No | | | classes held for the student, without the excused ones. Denormalized: fixed at the lock |
| ClassesAttended | smallint | No | | | present or late. Denormalized, as above |
| ClassesExcused | smallint | No | | | Denormalized, as above |
| AttendancePercent | decimal(5,2) | Yes | | | Denormalized, as above. Null when no class counted |
| AttendanceScaleId | int | No | FK | aca.AttendanceScale.Id | the version used |
| Marks | decimal(5,2) | Yes | | | out of the maximum of the scale; Denormalized, as above. Null when no class counted |

Indexes: `UX_CourseAttendance_RegistrationCourseId`, `IX_CourseAttendance_AttendanceStandingId`, `IX_CourseAttendance_AttendanceScaleId`.
Check constraints: `CK_CourseAttendance_Classes`: `ClassesCounted >= 0 AND ClassesExcused >= 0 AND ClassesAttended BETWEEN 0 AND ClassesCounted`; `CK_CourseAttendance_Percent`: `AttendancePercent` and
`Marks` are both null when `ClassesCounted = 0` and both set otherwise, with `AttendancePercent BETWEEN 0 AND 100` and `Marks >= 0`.
Seed data: none.

A section change after the lock does not touch this row: EXM1 finds it through the registration and the course (`CurriculumCourseId`), and not through the current line.

EXM1 reads `Marks`, scales them to the attendance component of the offering's mark scheme, and stores `AttendanceScaleId` with the result (FR-EXM-26).

### New seed rows in existing tables

#### sec.Permission and sec.RolePermission (new seed rows)

| Permission | Allowed roles |
|---|---|
| ACA.Registration.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| ACA.Registration.Manage (starts the opening again when the job failed) | Registrar |
| ACA.Registration.Export (export) | Registrar, DepartmentChairman |
| ACA.ClassPeriod.Manage | DepartmentChairman |
| ACA.Routine.View | Registrar, DepartmentChairman, DepartmentCoordinator, Teacher |
| ACA.Routine.Manage | DepartmentCoordinator, DepartmentChairman |
| ACA.Routine.Export (export) | DepartmentChairman, DepartmentCoordinator |
| ACA.Attendance.Record | Teacher |
| ACA.Attendance.Correct | DepartmentChairman |
| ACA.Attendance.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator |
| ACA.Attendance.Export (export) | DepartmentChairman, ControllerOfExaminations |
| ACA.ExcusedAbsence.Request | DepartmentCoordinator |
| ACA.ExcusedAbsence.Approve | DepartmentChairman |
| ACA.AttendanceScale.Manage | DepartmentChairman |

- A department role acts only in its own department (SR-04). To check a clash it sees of another department only the class, the teacher, the room and the time.
- `ACA.Attendance.Record` opens nothing by itself: the Facade checks the current assignment (FAC2). A teacher sees the published routines and the class lists of the own offerings, a mentor the attendance of the
  own section (`FAC.OwnSection.View`).
- A student sees the own registration, routine, attendance and standing without a permission.
- The medical certificate is personal data: only the Coordinator and the Chairman of the department open it, and each time is logged (NFR-PRV-01).

The seven notification events of FR-ACA-18 and the approval type EXA are in the seed of SEC1 already.

### Audit log of ACA2

Changes to all tables go to the audit log with the old and new values (FR-SEC-07), with two exceptions that would only fill it: the first save of the attendance of a class is one entry of
`aca.ClassSession`, and the rows that a background job creates are one entry per run. Every later change of a record is logged.

### Relationships of ACA2

The `CreatedBy` and `UpdatedBy` links are left out.

```mermaid
erDiagram
    Student ||--o{ Registration : "registers in"
    AcademicTerm ||--o{ Registration : "is for"
    Section ||--o{ Registration : "belongs to"
    Registration ||--o{ RegistrationCourse : lists
    Offering ||--o{ RegistrationCourse : "class list"

    Department ||--o{ ClassPeriodSet : "has versions"
    ClassPeriodSet |o--o| ClassPeriodSet : replaces
    ClassPeriodSet ||--o{ ClassPeriod : "made of"
    AcademicTerm ||--o{ ClassRoutine : "is for"
    Section ||--o{ ClassRoutine : follows
    ClassRoutine ||--o{ RoutineSlot : "made of"
    Offering ||--o{ RoutineSlot : "taught in"
    Faculty ||--o{ RoutineSlot : teaches
    Room ||--o{ RoutineSlot : hosts
    ClassPeriod ||--o{ RoutineSlot : "first period"
    ClassPeriod ||--o{ RoutineSlot : "last period"

    Offering ||--o{ ClassSession : "held as"
    RoutineSlot |o--o{ ClassSession : "due by"
    ClassSession |o--o| ClassSession : "makes up for"
    Room ||--o{ ClassSession : hosts
    Faculty ||--o{ ClassSession : holds
    ClassSession ||--o{ AttendanceRecord : has
    RegistrationCourse ||--o{ AttendanceRecord : has
    ClassSession ||--o{ ClassSessionCorrection : "corrected by"

    Registration ||--o{ ExcusedAbsence : has
    UploadedDocument ||--o{ ExcusedAbsence : proves
    ApprovalRecord |o--o{ ExcusedAbsence : authorises

    Department ||--o{ AttendanceScale : "has versions"
    AttendanceScale |o--o| AttendanceScale : replaces
    ApprovalRecord |o--o{ AttendanceScale : authorises
    AttendanceScale ||--o{ AttendanceScaleBand : "made of"
    Registration ||--o| AttendanceStanding : "ends with"
    AttendanceStanding ||--o{ CourseAttendance : "made of"
    RegistrationCourse ||--o| CourseAttendance : "ends with"
    AttendanceScale ||--o{ CourseAttendance : "marked by"
```

### Coverage of ACA2

| Requirement | Served by |
|---|---|
| FR-ACA-08, BR-09, SR-07, UR-08 | Registration, RegistrationCourse; the windows of CalendarEvent (ACA1); the dues with FIN1 |
| FR-ACA-09 | the registrations of the semester that are not Confirmed after the last registration day, and Active students without one; computed |
| FR-ACA-11, UR-19 | ClassPeriodSet, ClassPeriod, ClassRoutine, RoutineSlot; the clash rule under RoutineSlot |
| FR-ACA-12, BR-10, UR-16 | ClassSession, AttendanceRecord, ClassSessionCorrection; the AttendanceLock of CalendarEvent |
| FR-ACA-13, UR-20, UR-23 | ExcusedAbsence with `ACA.ExcusedAbsenceWeeks` |
| FR-ACA-14, BR-11 | computed during the semester; AttendanceStanding and CourseAttendance at the lock; the fine due with FIN1; the readmission list of STU2 reads AttendanceStanding |
| FR-ACA-15, BR-12, Section 13 | AttendanceScale, AttendanceScaleBand, CourseAttendance.Marks and AttendanceScaleId |
| FR-ACA-16, BR-08 | CoursePrerequisite (ACA1) with the results (EXM1); computed, never stored |
| FR-ACA-17, Section 12.1 | section and course registration lists: Registration, RegistrationCourse; unregistered students: as FR-ACA-09; attendance and standing: AttendanceRecord, AttendanceStanding; routine by section, teacher and room: RoutineSlot. PO attainment is FR-ACA-19 (ACA3) |
| FR-ACA-18, Section 12.2 | the events of SEC1: RegistrationOpened, RegistrationConfirmed, RegistrationBlocked, RoutinePublished, RoutineChanged, AttendanceNonCollegiate, AttendanceDisCollegiate |
| FR-STU-04, SR-11 | Student.Status decides who gets a registration; `CancelledAt` when the status ends the enrolment |
| FR-STU-15, UR-07, UR-11, UI-27 | the student's own registration with the reason that blocks it, routine and attendance |
| FR-FAC-07, FR-FAC-08, FR-FAC-10, UI-29 | class lists and classes per teacher (FacultyId), attendance per section for the mentor |
| BR-06 | the lengths of the class periods; the page shows the weekly periods of an offering beside its credits |
| BR-41, BR-42, BR-43 | ApprovalRecordId, ended and cancelled rows, `CK_ExcusedAbsence_NotOwnApproval` |
| SR-03 | versions of the class periods and the attendance scale; the thresholds kept with the standing |
| SR-08 | the eligibility check of EXM1 reads Registration.Status and AttendanceStanding.Standing |
| SR-12, SR-15 | "Two people at once"; the opening and the lock are background jobs that can be run again |
| Section 11.1 | registration; attendance record with excused absence; the attendance scale of the examination list |

### Open points of ACA2 for the product owner

Approving ACA2 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **When is a registration late, and what are days 11 to 15 for?** (Q-74) BR-09 has a window of 5 days, a late window of 5 days and a last day after 15. Proposed: the student submits the registration in the window
   (days 1 to 5) or, with the late fine, in the late window (days 6 to 10). After day 10 nobody can submit any more, but a submitted registration can still be paid and confirmed until day 15.
2. **Attendance before the registration is confirmed** (Q-75). Teaching starts on the first day of the window. Proposed: until the last registration day the teacher records every student of the section whose registration is
   not cancelled. Whoever is not confirmed on that day leaves the class list, and the records do not count. A confirmed student's attendance counts from the first class.
3. **The 3 days for changes** (Q-76). Proposed: a teacher may record a class on any day before the attendance lock, and change it until the end of the third calendar day after the first save.
4. **How the average is made** (Q-77). Proposed: the plain average of the course percentages, each course counting the same, whatever its credits or number of classes. Percentages are kept to 2 decimals, rounded half up, and the
   standing is read from the stored average: 74.99 is non-collegiate, and 74.996 becomes 75.00 and is collegiate. A course in which no class counted is left out of the average.
5. **Class periods.** The specification gives no times. Proposed starting values: theory periods of 60 minutes from 08:00 to 13:00 and from 14:00 to 17:00, sessional periods of 90 minutes at 08:00, 09:30, 11:00, 14:00 and 15:30. The
   Chairman changes them for a later semester.
6. **Publishing with a clash.** FR-ACA-11 says "warns". Proposed: a routine with a clash can be published after the department confirms the warning, because two sections may share one lecture.
7. **Three weeks of excused absence.** Proposed: 21 calendar days per semester in total, in one or more periods.
8. **A course without any class at the lock.** Proposed: the Chairman sees such courses in a list before the lock. If one is still empty then, its attendance marks stay empty, and EXM1 shows the missing marks to the
   committee instead of counting 0.
9. **Messages about the standing** during the semester start after the last registration day, so that one missed class in the first week sends no warning. Proposed.
10. **Who sets the periods and the scale, and who sees the registrations** is only partly stated. Proposed: the permissions above.
11. **After the attendance lock** nothing can be changed, also not by the Chairman, because FR-ACA-12 says that attendance locks. Proposed: so it is,
    and mistakes must be found before the lock. A wrong attendance mark can still be put right in the result (BR-32), but a wrong dis-collegiate standing could not, and that student would miss the examinations. Say so if the Chairman
    shall be able to correct a standing after the lock with an approval reference.
12. **Suspended for part of a semester.** Proposed: a student who returns in the same semester gets the old registration back, and the classes during the suspension do not count. Someone who becomes Active for the first time after day 10 (a late
    readmission or return) is submitted by the Registrar in the same step, without a late fine, because the delay was not the student's.
13. **Which classes count.** Proposed: after a section change the classes of the old section count for the same course; a student who joins later is counted from the first class on the new list; a make-up class may be on a Friday or Saturday, but not on
    a declared holiday.
14. **No standing at all.** A semester with only a project, an internship or a viva voce course has no attendance to average. Proposed: the standing is "not applicable", and the student may sit.

## ACA3: attainment of program outcomes (Draft)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-ACA-19; the report "PO attainment by batch" of Section 12.1
- Depends on approved keys: SEC1, ACA1. **Needs before its migration:** EXM1 (`exm.OutcomeAttainment`)
- Size: **no new table and no changed table**, only 2 permissions with their matrix rows

The report is computed from what is stored already, so a stored copy could only go out of step:

1. `exm.OutcomeAttainment` holds, per offering and course outcome, how many students were counted and how many reached the target. It is kept as it was at the publication (FR-EXM-28).
2. `aca.CourseOutcomeMap` says how strongly a course outcome supports a program outcome (1 to 3).
3. The attainment of a course outcome for a batch is the sum of the students who reached it over all sections, divided by the sum of the students counted.
4. The attainment of a program outcome for a batch is the average of the attainments of its course outcomes, weighted with the strength: sum(attainment × strength) ÷ sum(strength). Only active outcomes and
   active lines of the map take part, and an outcome for which no student was counted is left out.
5. The report shows each program outcome with the courses behind it, so that every number can be traced (NFR-DAT-02). Courses without a computed attainment are listed as missing and are not counted as 0.

A line of the map can no longer be changed once an attainment was computed with its course outcome (ACA1, FR-ACA-03), so the report of an earlier year does not move when later courses are mapped. Only a corrected result changes it, because EXM1 then computes the attainment again.

### New seed rows of ACA3 (sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| ACA.Attainment.View | DepartmentChairman, Registrar |
| ACA.Attainment.Export (export) | DepartmentChairman |

A Chairman sees only the own department (SR-04).

### Coverage of ACA3

| Requirement | Served by |
|---|---|
| FR-ACA-19 | OutcomeAttainment (EXM1), CourseOutcomeMap and ProgramOutcome (ACA1); computed |
| Section 12.1, PO attainment by batch | the same, with the export |

### Open points of ACA3 for the product owner

Approving ACA3 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **How the attainment of a program outcome is computed** is not stated. Proposed: the average weighted with the strength, as in point 4.
2. **Quality assurance** is named as a user of the report, but there is no such role (FR-SEC-03). Proposed: the Chairman exports the report for them, and the Registrar may see it.
