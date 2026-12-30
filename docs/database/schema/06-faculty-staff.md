# Schema: Faculty and Staff (FAC1)

- Status: Approved on 2026-12-21; built by the migration `FAC1_FacultyStaff`
- Requirements covered: FR-FAC-01 to FR-FAC-04; the status of FR-FAC-09; the external persons of FR-FAC-06; the rank used by
  BR-30; the data behind FR-WEB-08; SR-02, SR-25
- Depends on approved keys: SEC1
- Size: 7 tables
- Later key of this module: FAC2 (teachers of an offering, mentors) gets its own section in this file

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as
  defined in `07-administration-security.md`. Every table below is audited, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`.
- **Email and phone** are the `Email` and `MobileNumber` of the person's account. SEC1 settled that they are stored only there.
  The profile screens show them but never change them: the link for a new password and the code at sign-in go there, so whoever
  changes them can take over the account. Only the System Administrator does (FR-SEC-04, Q-10).
- Salary, leave and service records belong to the later HR module and are left out on purpose.

## Tables: employees

### fac.Employee

Purpose: what every faculty and staff member has in common. Requirements: FR-FAC-01, FR-FAC-03, FR-FAC-04, FR-FAC-09.
Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| EmployeeReference | nvarchar(30) | No | UX | | the university's number for the person, the link to the future HR module |
| UserAccountId | int | No | UX | sec.UserAccount.Id | the person's account (open point 1) |
| NameEnglish | nvarchar(200) | No | IX | | the profile screen also writes it to `UserAccount.DisplayName` (SEC1, open point 3) |
| NameBangla | nvarchar(200) | Yes | | | required for faculty; the Facade checks this |
| PhotoDocumentId | int | Yes | FK | sec.UploadedDocument.Id | category Photo |
| Status | nvarchar(30) | No | IX | | Active, OnLeave, Left. Denormalized: the status of the latest row of `fac.EmployeeStatusHistory` that has taken effect, because every assignment screen filters on it (FR-FAC-09) |

Indexes: `UX_Employee_EmployeeReference`, `UX_Employee_UserAccountId`, `IX_Employee_NameEnglish`, `IX_Employee_Status`,
`IX_Employee_PhotoDocumentId`.
Check constraints: `CK_Employee_Status`; `CK_Employee_EmployeeReference`: not empty.
Seed data: none.

- One table gives the reference one unique index over faculty and staff. The same person may be a teacher and hold an office
  post; they then have one row here and one in each table below.
- A profile is never deleted. Someone who leaves gets the status Left, and the System Administrator ends their roles or
  account. A new assignment needs an Active
  person whose post as a teacher has not ended (`Faculty.IsActive`, FR-FAC-09); FAC2 and EXM1 check both.
- The account is chosen from a short list that shows only the name and user name of accounts without a profile, so nobody needs
  `SEC.User.View` for it. An account has an employee profile or an external one, not both; the Facade checks this.

### fac.EmployeeStatusHistory

Purpose: every change of the status, following the status history pattern. Requirements: FR-FAC-09, FR-FAC-04, BR-42.
Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| EmployeeId | int | No | FK | fac.Employee.Id | |
| OldStatus | nvarchar(30) | Yes | | | null for the first row, made with the profile |
| NewStatus | nvarchar(30) | No | | | Active, OnLeave, Left |
| EffectiveDate | date | No | | | today or earlier; a leave planned for later is entered when it starts |
| Reason | nvarchar(500) | Yes | | | required after the first row; the Facade checks this |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | the paper order, where there is one |
| CorrectsId | int | Yes | FK | fac.EmployeeStatusHistory.Id | a row with a wrong date that this one replaces, with the same two statuses |

Indexes: `IX_EmployeeStatusHistory_EmployeeId_EffectiveDate`, `IX_EmployeeStatusHistory_ApprovalRecordId`,
`UX_EmployeeStatusHistory_First` (unique on EmployeeId, where `OldStatus IS NULL AND CorrectsId IS NULL`),
`UX_EmployeeStatusHistory_CorrectsId` (unique, where not null).
Check constraints: `CK_EmployeeStatusHistory_OldStatus`, `CK_EmployeeStatusHistory_NewStatus`: the values above;
`CK_EmployeeStatusHistory_Change`: `OldStatus IS NULL OR OldStatus <> NewStatus`.
Seed data: none.

The status in force is the `NewStatus` of the row with the latest `EffectiveDate` that no other row corrects; on the same date the
higher `Id` wins. The Facade accepts a new row only when its `OldStatus` is the status in force and its `EffectiveDate` is not
before that of the row it follows. A wrong status is put right with a new row. A wrong date is put right with a correcting
row, which takes the place of the wrong one: it repeats its two statuses, and its date stays between the rows before and after.

Rows are never changed or deleted. The user is `CreatedBy`. The row and the new `Employee.Status` are saved in one
transaction (SR-12).

### fac.Faculty

Purpose: the academic side of a teacher's profile. Requirements: FR-FAC-01, FR-FAC-02, BR-30. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| EmployeeId | int | No | UX | fac.Employee.Id | |
| DepartmentId | int | No | FK | aca.Department.Id | home department; teaching in another one is an assignment (FR-FAC-05) |
| Designation | nvarchar(30) | No | | | Lecturer, AssistantProfessor, AssociateProfessor, Professor |
| FacultyType | nvarchar(30) | No | | | FullTime, PartTime, Guest |
| Specialisation | nvarchar(500) | Yes | | | as the teacher words it |
| IsActive | bit | No | | | default 1; 0 when the person no longer teaches but keeps an office post |

Indexes: `UX_Faculty_EmployeeId`, `IX_Faculty_DepartmentId_Designation`, `IX_Faculty_FacultyType`.
Check constraints: `CK_Faculty_Designation`, `CK_Faculty_FacultyType`: the values above.
Seed data: none.

- The order of the designations is a rule in the Facade, which compares them for a committee (BR-30). EXM1 stores
  the designation and the department or university that a member had when appointed, so a later change does not touch an old
  committee.
- The limits of a part-time or guest teacher follow from `FacultyType`, not from a separate role. The end of their account 30
  days after their last result (`FAC.GuestAccountExpiryDays`) is written to `UserAccount.ExpiresOn` when EXM1 publishes it.

### fac.FacultyQualification

Purpose: the degrees of a teacher. Requirements: FR-FAC-01, FR-WEB-08. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| FacultyId | int | No | FK | fac.Faculty.Id | |
| Degree | nvarchar(100) | No | | | for example PhD |
| Subject | nvarchar(200) | Yes | | | |
| Institution | nvarchar(200) | No | | | |
| AwardedYear | smallint | Yes | | | |
| IsActive | bit | No | | | default 1; off for a line entered by mistake, which is then no longer shown |

Indexes: `UX_FacultyQualification` (unique on FacultyId, Degree, Institution, Subject, without a filter: two lines
without a subject are duplicates too).
Check constraints: `CK_FacultyQualification_AwardedYear`: null or `BETWEEN 1950 AND 2100`.
Seed data: none.

Lists show the latest degree first. No line is deleted.

### fac.Office

Purpose: the offices in which non-faculty staff work. Requirements: FR-FAC-04, Section 2.3. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(10) | No | UX | | |
| Name | nvarchar(100) | No | UX | | |
| IsActive | bit | No | | | default 1; an office is never deleted |

Indexes: `UX_Office_Code`, `UX_Office_Name`.
Check constraints: none.
Seed data: REG Registrar's Office; COE Office of the Controller of Examinations; ACC Accounts Office; LIB Library;
HALL Residential Halls; IT IT Office (open point 2).

It is not the list of approving bodies: the Syndicate or a committee decides but employs nobody, and the library decides
nothing under BR-41. STU2 adds the versioned clearance list of BR-38 (Section 13): its entries refer to
these offices or mean the student's own department.

### fac.Staff

Purpose: the post of a non-faculty staff member. Requirements: FR-FAC-04. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| EmployeeId | int | No | UX | fac.Employee.Id | |
| Designation | nvarchar(100) | No | | | free text, for example Section Officer |
| DepartmentId | int | Yes | FK | aca.Department.Id | for department staff |
| OfficeId | int | Yes | FK | fac.Office.Id | for office staff |
| IsActive | bit | No | | | default 1; 0 when the person gave up this post but still teaches |

Indexes: `UX_Staff_EmployeeId`, `IX_Staff_DepartmentId`, `IX_Staff_OfficeId`.
Check constraints: `CK_Staff_Place`: exactly one of `DepartmentId` and `OfficeId` is set.
Seed data: none.

## Tables: external persons

### fac.ExternalExaminer

Purpose: an examiner or committee member from another university. Requirements: FR-FAC-06, BR-30, BR-31. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UserAccountId | int | No | UX | sec.UserAccount.Id | the limited account; without an assignment it opens nothing |
| NameEnglish | nvarchar(200) | No | IX | | also written to `UserAccount.DisplayName` |
| Designation | nvarchar(30) | No | | | the values of `fac.Faculty`; an external committee member is at least an Associate Professor (BR-30) |
| University | nvarchar(200) | No | | | |
| DepartmentName | nvarchar(150) | No | | | the department at that university |
| IsActive | bit | No | | | default 1; off: not offered for new duties |

Indexes: `UX_ExternalExaminer_UserAccountId`, `IX_ExternalExaminer_NameEnglish`.
Check constraints: `CK_ExternalExaminer_Designation`.
Seed data: none.

A teacher of another department of this university is not external here: they have a `fac.Faculty` row. External persons have
no employee reference, because the university does not employ them. A second examiner
or an external committee member can be either kind (BR-30, BR-31), so EXM1 refers to them with two nullable foreign keys, to
`fac.Faculty` and `fac.ExternalExaminer`, of which exactly one is set.

## Audit log

Changes to Employee, EmployeeStatusHistory, Faculty, FacultyQualification, Office, Staff and ExternalExaminer go to the audit log. The old
and new values are logged.

## Permissions (seed of sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| FAC.Profile.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator, SystemAdministrator |
| FAC.Faculty.Manage | Registrar, DepartmentCoordinator |
| FAC.Staff.Manage | Registrar |
| FAC.Office.Manage | Registrar |
| FAC.External.Manage | ControllerOfExaminations, ExamOfficeStaff |

- A department role sees and changes only the people of its own department (SR-04). Everyone sees their own profile without a
  permission.
- `FAC.Profile.View` covers external persons only for roles with a university-wide scope; a department role finds them when it
  assigns a duty (EXM1).
- Nobody changes their own designation, faculty type, post or status, whatever permission they hold (BR-43, Q-10).
- For a person with both posts, the Coordinator changes only the `fac.Faculty` row; the shared data and the status are changed by
  the Registrar.

## Relationships

The `CreatedBy` and `UpdatedBy` links to `UserAccount` are left out.

```mermaid
erDiagram
    UserAccount ||--o| Employee : "signs in as"
    UserAccount ||--o| ExternalExaminer : "signs in as"
    UploadedDocument |o--o{ Employee : "photo of"
    Employee ||--o{ EmployeeStatusHistory : has
    ApprovalRecord |o--o{ EmployeeStatusHistory : orders
    EmployeeStatusHistory |o--o| EmployeeStatusHistory : corrects
    Employee ||--o| Faculty : teaches
    Employee ||--o| Staff : "works as"
    Department ||--o{ Faculty : "home of"
    Faculty ||--o{ FacultyQualification : holds
    Department |o--o{ Staff : employs
    Office |o--o{ Staff : employs
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-FAC-01 | Employee, Faculty, FacultyQualification; email and phone in UserAccount |
| FR-FAC-02 | Faculty.FacultyType; UserAccount.ExpiresOn with `FAC.GuestAccountExpiryDays`. What such a teacher sees is checked in the Facade; the assigned offerings come with FAC2 |
| FR-FAC-03 | Employee.EmployeeReference |
| FR-FAC-04 | Employee, EmployeeStatusHistory, Staff, Office; email and phone in UserAccount |
| FR-FAC-06 | ExternalExaminer; the assigned scripts and committees come with EXM1 |
| FR-FAC-09 | Employee.Status, EmployeeStatusHistory; the reassignment with history comes with FAC2 |
| FR-WEB-08 | Employee, Faculty, FacultyQualification, Department, UserAccount.Email |
| BR-30 | Designation of Faculty and ExternalExaminer |
| Section 11.1 | Faculty, staff and external examiner are here; offering teacher and mentor assignment come with FAC2 |
| Section 12.1 reports | none needs only these tables; the teaching load (FR-FAC-11) comes with FAC2 |

## Open points for the product owner

Approving FAC1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Does every staff member get an account?** FR-FAC-04 asks for the official email and phone of each one, and SEC1 keeps
   these only on the account. Proposed: yes. An account without a role opens nothing but the person's own profile.
2. **Offices.** Please check the list. Proposed: the offices that Sections 2.3 and 3 name.
3. **Who keeps the profiles** is not stated. Proposed: the Registrar for everyone, the Department Coordinator for the teachers
   of their own department, and the Controller's office for external examiners. The System Administrator still makes the
   accounts and changes their email and phone (FR-SEC-04), so a profile is added to an account that exists.
4. **Form of the employee reference.** Proposed: the number the university uses today, typed as it is. The system only checks
   that nobody else has it.
5. **No history of designations.** A promotion replaces the old designation, and the audit log keeps it. Service history
   belongs to the HR module. Say so if the earlier designations must be shown on screen.
6. **Status of non-faculty staff.** FR-FAC-04 asks for a status without naming the values. Proposed: the three of teachers.
7. **Changing one's own email or phone.** Today a teacher asks the System Administrator. Proposed: keep it so. Letting people do
   it themselves, confirmed by a code to the old and the new address, can come later without a table change.

## FAC2: teachers of an offering and mentors

- Status: Approved on 2026-12-30; built by the migrations `FAC2_TeachersMentors` and `FAC2_KeyName` (the approved name of one key)
- Requirements covered: FR-FAC-05, FR-FAC-07 to FR-FAC-11, the assigned offerings and the account expiry of FR-FAC-02, BR-10, BR-31
  (the two parts of a paper), BR-41, BR-42, SR-04, SR-12, SR-25; UR-15, UR-18, UR-19, UI-29, UI-30
- Depends on approved keys: SEC1, ACA1, FAC1. Not on STU1: the class lists read the students of STU1 and ACA2 later
- Size: 3 new tables, new seed rows (6 permissions and their matrix rows). No existing table changes.

How it works:

1. **Teachers of an offering.** The department of the batch gives an active offering one or more teachers, from any department. An
   assignment counts from the moment it is made until it is ended; a semester that ends does not end it, so a teacher
   still sees their earlier offerings and the history shows who taught.
2. **One teacher** does everything a course teacher does, so there are no duty rows. **Two or more** share the work: each
   mark component that the course teacher enters, and each part of the semester-final paper, belongs to one of them
   (FR-FAC-05). The second teacher and the complete division are saved together.
3. **Reassigning** ends one assignment and starts another in one transaction, with a reason. The new row names the one it
   replaces and takes over its duties. The marks and attendance that the first teacher entered stay under that person's name.
4. **Status** (FR-FAC-09). A new assignment, as a teacher or a mentor, needs an Active person with `Faculty.IsActive = 1` and an active
   account that does not end before the last day of the semester; otherwise the System Administrator first moves the last day of
   the account (FR-SEC-04). So a guest teacher who is assigned again is not locked out in the middle of the semester. When someone
   goes on leave or leaves, their assignments stay until the department reassigns them. The page lists every offering without a
   teacher, or with one who is no longer active; it looks only at Active offerings of semesters that have not ended or whose marks
   are not published yet.
5. **What a teacher may do** (FR-FAC-08, SR-04) is read from these tables at every request: attendance and in-course marks only for
   an offering with a current assignment, a component only for the teacher whose duty it is, nothing for any other offering.
   Someone who was replaced sees the offering no longer. Examiners get their scripts from the committee (EXM1).
6. **Mentors.** Each section has at most one mentor at a time. The role Mentor is not given by hand: it is held while an
   assignment is current (SEC1).

### Tables of FAC2

All three tables are audited (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `RowVersion`), and all foreign keys are
`ON DELETE NO ACTION`.

**History** (FR-FAC-05, BR-42). In all three tables no row is ever deleted, and of a saved row only the end is written, once: `EndedAt`, with
`EndReason` where the table has it. `fac.OfferingTeacher.ApprovalRecordId` may also be added later or follow a corrected record (BR-41). Every
other change is a new row.

**Two people at once** (SR-12). Every change of a teacher or a duty also updates the row of the parent `aca.Offering`, and every change of a mentor
that of `aca.Section`, so the `RowVersion` of the parent finds a second person who assigns, divides or cancels at the same moment. The
indexes alone would let two "first" teachers of one offering through.

#### fac.OfferingTeacher (new)

Purpose: who teaches an offering, from when to when. Requirements: FR-FAC-02, FR-FAC-05, FR-FAC-07, FR-FAC-08, FR-FAC-09, FR-FAC-11.
Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OfferingId | int | No | FK | aca.Offering.Id | |
| FacultyId | int | No | FK | fac.Faculty.Id | a teacher of any department |
| ReplacesId | int | Yes | FK | fac.OfferingTeacher | composite key with OfferingId: the assignment of the same offering that this one took over |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | the recommendation of the Academic Committee, where the department records it (open point 4) |
| AssignedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current |
| EndReason | nvarchar(500) | Yes | | | required with EndedAt |

Indexes: `UX_OfferingTeacher_OfferingId_FacultyId_Current` (unique on OfferingId, FacultyId, where `EndedAt IS NULL`): a person is assigned
once at a time, but may come back later; `UX_OfferingTeacher_Id_OfferingId` (unique key, for the composite foreign keys);
`UX_OfferingTeacher_ReplacesId_OfferingId` (unique, where `ReplacesId IS NOT NULL`): an assignment is taken over once;
`IX_OfferingTeacher_OfferingId`; `IX_OfferingTeacher_FacultyId_EndedAt` (the portal of a teacher and the load);
`IX_OfferingTeacher_ApprovalRecordId`.
Check constraints: `CK_OfferingTeacher_Ended`: `EndedAt` and `EndReason` are both null or both set, and `EndedAt >= AssignedAt`;
`CK_OfferingTeacher_Replaces`: `ReplacesId IS NULL OR ReplacesId <> Id`.
Seed data: none.

A cancelled offering keeps its assignments, gets no new ones, and does not count in the load.

#### fac.OfferingTeacherDuty (new)

Purpose: which teacher of a shared offering enters which component and is responsible for which part of the paper. Requirements: FR-FAC-05,
FR-FAC-08, BR-31, FR-EXM-03, FR-EXM-12. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OfferingTeacherId | int | No | FK | fac.OfferingTeacher | composite key with OfferingId |
| OfferingId | int | No | FK | fac.OfferingTeacher | Denormalized: follows from the assignment; needed for the unique index "one teacher per duty". The composite key keeps the two equal |
| ComponentType | nvarchar(30) | No | | | ContinuousAssessment, SemesterFinal, LabPerformance, FinalLabTest, VivaVoce, Report, Presentation: every value of `exm.MarkSchemeComponent` except Attendance, because a department may put any of them in its scheme (BR-14) |
| PaperPart | nvarchar(1) | Yes | | | A or B, only for SemesterFinal |
| AssignedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current; set when the duty moves to somebody else or the assignment ends |

Indexes: `UX_OfferingTeacherDuty_OfferingId_ComponentType_PaperPart_Current` (unique, where `EndedAt IS NULL`): one teacher per duty. SQL
Server treats two nulls in a unique index as equal, so it also holds for the components without a part;
`IX_OfferingTeacherDuty_OfferingTeacherId_OfferingId`.
Check constraints: `CK_OfferingTeacherDuty_ComponentType`: the values above; `CK_OfferingTeacherDuty_PaperPart`:
`(ComponentType = 'SemesterFinal' AND PaperPart IS NOT NULL AND PaperPart IN ('A','B')) OR (ComponentType <> 'SemesterFinal' AND PaperPart IS NULL)`;
`CK_OfferingTeacherDuty_Ended`: `EndedAt IS NULL OR EndedAt >= AssignedAt`.
Seed data: none.

- The duty names a component type and not a row of `exm.MarkSchemeComponent`, because an offering can move to a newer scheme version
  (ACA1). When a new version adds or removes a component of a shared offering that has not started, the page asks the department
  to complete the division, and marks for that component wait until it is done.
- Only theory and sessional courses are divided: every component of the scheme except Attendance, with SemesterFinal as its two parts. By
  default these are ContinuousAssessment and the parts A and B for a theory course, and LabPerformance, FinalLabTest and VivaVoce for a
  sessional one. Offerings of the other types have no duty rows, however many teachers they have: in a project, thesis or
  internship the marks belong to the supervisor and board of each student, and in a viva voce course to the committee (BR-15), so EXM1 keeps them.
- Attendance has no duty row: its mark is computed (BR-12), and each class is recorded by the teacher who held it (Q-47).
- The teacher of Part A or Part B is only the proposal of the department for that half: EXM1 offers them to the committee chairman as a
  setter and as the first examiner of the part (BR-31, FR-EXM-03). The chairman assigns per course and the duties here are per
  section, so EXM1 also settles what happens when the sections of one course are divided differently.

#### fac.MentorAssignment (new)

Purpose: the mentor of a section, from when to when. Requirements: FR-FAC-10, UR-18, FR-ACA-14, UI-29. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| SectionId | int | No | FK | aca.Section.Id | |
| FacultyId | int | No | FK | fac.Faculty.Id | |
| AssignedAt | datetimeoffset(0) | No | | | |
| EndedAt | datetimeoffset(0) | Yes | | | null: current |
| EndReason | nvarchar(500) | Yes | | | required with EndedAt |

Indexes: `UX_MentorAssignment_SectionId_Current` (unique on SectionId, where `EndedAt IS NULL`); `IX_MentorAssignment_SectionId_AssignedAt`
(the history); `IX_MentorAssignment_FacultyId_EndedAt` (the role and the portal of a mentor).
Check constraints: `CK_MentorAssignment_Ended`: `EndedAt` and `EndReason` are both null or both set, and `EndedAt >= AssignedAt`.
Seed data: none.

A section has one mentor at a time, so the order of its rows shows who followed whom. The assignment lasts over the semesters until
it is ended. When the batch is archived (FR-SEC-16) it ends with that reason.

#### Rules kept by the Facade

They span several rows; the tests of FAC2 prove each one:

- An offering with one current teacher has no current duty. A theory or sessional offering with two or more has a current duty for every
  component of its scheme version except Attendance, with both parts for SemesterFinal, and every teacher has at least one. The only
  exception is the time after a new scheme version, until the department completes the division.
- A current duty belongs to a current assignment.
- `ReplacesId` names an assignment that ended when this one began.
- A teacher or mentor is Active, still teaches, and has an active account at the moment of the assignment (FR-FAC-09).
- After the last day of the semester, the teachers of an offering no longer change, except that the Chairman may reassign one while
  its marks are not published, or assign one where none is left, because someone must be able to complete them (open point 5).
- EXM1 sets the end of the account of a part-time or guest teacher (30 days after the result, FR-FAC-02) only when no other current
  assignment of that person has an unpublished result.

#### sec.Permission and sec.RolePermission (new seed rows)

| Permission | Allowed roles |
|---|---|
| FAC.OfferingTeacher.Manage | DepartmentCoordinator, DepartmentChairman |
| FAC.Mentor.Manage | DepartmentCoordinator, DepartmentChairman |
| FAC.OwnOffering.View | Teacher |
| FAC.OwnSection.View | Mentor |
| FAC.Load.View | Registrar, DepartmentChairman, DepartmentCoordinator |
| FAC.Load.Export (export) | Registrar, DepartmentChairman |

- UR-19 names the Coordinator for the teachers; the other rows are proposals (open point 6). Who sees the offerings sees their
  teachers (`ACA.Offering.View`).
- A department role assigns teachers to the offerings and mentors to the sections of its own department. To choose a teacher of
  another department it sees only their name, designation and department.
- `FAC.OwnOffering.View` and `FAC.OwnSection.View` open nothing by themselves: the Facade checks the current assignment (SR-04).
- A department role sees the load of the teachers of its own department, with all their offerings, and of other teachers only the
  offerings of its own department. Everyone sees their own load without a permission.

### Audit log of FAC2

Changes to the three tables go to the audit log, with the old and new values.

### Relationships of FAC2

```mermaid
erDiagram
    Offering ||--o{ OfferingTeacher : "taught by"
    Faculty ||--o{ OfferingTeacher : teaches
    OfferingTeacher |o--o| OfferingTeacher : replaces
    ApprovalRecord |o--o{ OfferingTeacher : recommends
    OfferingTeacher ||--o{ OfferingTeacherDuty : "is responsible for"
    Section ||--o{ MentorAssignment : "followed by"
    Faculty ||--o{ MentorAssignment : mentors
```

### Coverage of FAC2

| Requirement | Served by |
|---|---|
| FR-FAC-02 | OfferingTeacher limits a part-time or guest teacher to the assigned offerings; the last assigned offering gives the end of the account when EXM1 publishes its result |
| FR-FAC-05 | OfferingTeacher, OfferingTeacherDuty; the history is in the ended rows |
| FR-FAC-06 | ExternalExaminer (FAC1); the scripts and committees that limit these accounts come with EXM1, so this item waits for EXM1 |
| FR-FAC-07 | assigned offerings here; class lists with STU1 and ACA2, routine and attendance with ACA2, marks and examination duties with EXM1; notices exist |
| FR-FAC-08 | OfferingTeacher and OfferingTeacherDuty, checked at every request; examiners with EXM1 |
| FR-FAC-09 | Employee.Status (FAC1) with point 4; EndedAt, EndReason and ReplacesId for the reassignment |
| FR-FAC-10 | MentorAssignment; attendance, results and promotion standing are read from ACA2, EXM1 and STU2 |
| FR-FAC-11 | computed from OfferingTeacher, Offering and CurriculumCourse.Credits; examination duties with EXM1. Nothing is stored |
| UI-30 | an Active offering without a current row in OfferingTeacher, in a semester that has not ended |
| UI-29, UR-15, UR-18 | the current rows of OfferingTeacher and MentorAssignment; today's classes come with ACA2, marks with EXM1 |
| UR-19 | OfferingTeacher with `FAC.OfferingTeacher.Manage`; the class routine comes with ACA2 |
| BR-10 | the current OfferingTeacher; the classes come with ACA2 |
| BR-31, FR-EXM-03, FR-EXM-12 | OfferingTeacherDuty: the component of each teacher, and the proposal for Part A and Part B |
| BR-41, BR-42 | ApprovalRecordId; "History" above |
| SR-04 | the permissions with the check of the current assignment, point 5 |
| SR-12 | one transaction for a reassignment or division; "Two people at once" above |
| SR-25 | the foreign keys to Faculty, which leads to the one employee reference (FAC1) |

### Open points of FAC2 for the product owner

Approving FAC2 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Attendance with two teachers** (Q-47). FR-FAC-05 gives each mark component to one teacher, but the attendance mark is computed.
   Proposed: each teacher records the classes that they hold, as the routine says.
2. **Teaching load of a shared or reassigned offering** (Q-48). Proposed: the credits are divided equally among the teachers who are
   current at the end of the semester; the report lists someone who was replaced with the dates and without credits. A project or
   thesis over two semesters has one offering in each, so half of its credits count in each semester.
3. **Who may be a mentor** (Q-49). Proposed: a full-time teacher of the section's own department, because part-time and guest teachers see
   no student data beyond their class lists (FR-FAC-02). A teacher may follow more than one section.
4. **The recommendation of the Academic Committee.** Section 2.3 says that it recommends course teachers, but no FR asks for a
   reference. Proposed: the reference is optional, with the type ORD; one record may cover all offerings of a semester.
5. **Changes after the semester.** Proposed as in the last rule above. Say so if the teachers must stay fixed even when one leaves
   before the marks are complete.
6. **Who assigns and who sees the load** is only partly stated. Proposed: the permissions above.
7. **An assignment starts at once.** A reassignment for a later day is entered on that day, as with the status (FAC1).
8. **More than two teachers.** FR-FAC-05 allows "one or more" and describes two. Proposed: no upper limit; the paper still has only
   Part A and Part B (BR-31), and every
   teacher has a duty, so a theory course with the usual scheme has at most three.
9. **The role Teacher is not given by an assignment.** The System Administrator gives it with the account (SEC1). The page warns
   when an assigned person does not have it, because they could not open the offering.
