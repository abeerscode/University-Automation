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
