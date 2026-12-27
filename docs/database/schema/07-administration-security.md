# Schema: Administration and Security (SEC1)

- Status: Approved in `../approvals.md`; built by the migration `SEC1_AdministrationSecurity`
- Requirements covered: FR-SEC-01 to FR-SEC-16; BR-01, BR-41, BR-42, BR-43; SR-03, SR-04, SR-12 to SR-18, SR-20;
  NFR-SEC-02, NFR-SEC-04, NFR-SEC-06, NFR-PRV-01, NFR-PRV-02, NFR-PRV-04, NFR-PRV-05, NFR-AVL-02, NFR-AVL-03,
  NFR-INT-07 to NFR-INT-10, NFR-DAT-01; the notice part of FR-WEB-03 and FR-WEB-07; the account part of
  FR-ADM-02 and FR-FAC-02
- Depends on approved keys: none (this is the first key)
- Size: 30 tables (29 in `sec`, 1 in `aca`)

## Conventions used in this file

- **Audit columns.** A table marked "Audited: yes" also has the five standard columns below. They are not repeated
  in each table.

  | Column | Type | Null | Key | References | Notes |
  |---|---|---|---|---|---|
  | CreatedAt | datetimeoffset(0) | No | | | set by the audit interceptor |
  | CreatedBy | int | Yes | FK | sec.UserAccount.Id | null when a scheduled system job or a visitor made the row. A job that a user started runs as that user |
  | UpdatedAt | datetimeoffset(0) | Yes | | | null until the first change |
  | UpdatedBy | int | Yes | FK | sec.UserAccount.Id | |
  | RowVersion | rowversion | No | | | concurrency (SR-12) |

- **Append-only tables** marked "Audited: no" are written once and never changed. They have none of these columns.
- The `CreatedBy` and `UpdatedBy` foreign keys exist in the database but have no index: user accounts are never
  deleted and no list filters on them. Every other foreign key has an index, either its own or as the first column
  of the index named.
- All foreign keys are `ON DELETE NO ACTION`.
- The codes of permissions, parameters and notification events start with the module code and a dot, for example
  `EXM.AdmitCardReady`. A check enforces the prefix ("module prefix" below): `ADM.`, `STU.`, `ACA.`, `EXM.`, `FIN.`, `FAC.`, `SEC.` or `WEB.`.
  The module is read from the prefix and not stored again.
- Unique indexes treat two nulls as equal (SQL Server behaviour). A null `DepartmentId`, meaning "whole
  university", is therefore also kept unique. EF Core adds an `IS NOT NULL` filter to such an index by itself, so
  the configuration turns that off (`HasFilter(null)`) or sets exactly the filter written here.

## Tables: shared master data

### aca.Department

Purpose: the departments that roles, parameters, approvals and notices refer to. Requirements: FR-SEC-03,
FR-ACA-01, BR-01, BR-04, SR-02. Audited: yes.

It belongs to Academic Management but is created here, because a department-scoped role needs it. ACA1 adds
programs and whatever else the department needs; it does not create this table again.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(10) | No | UX | | short code; the DEPT part of an approval reference (BR-41) |
| IdCode | nvarchar(2) | No | UX | | the 2 digits used in the student ID (BR-04) |
| Name | nvarchar(150) | No | UX | | |
| IsActive | bit | No | | | default 1; a department is never deleted |

Indexes: `UX_Department_Code`, `UX_Department_IdCode`, `UX_Department_Name`.
Check constraints: `CK_Department_IdCode`: `IdCode LIKE '[0-9][0-9]'`.
Seed data: CSE / 01 / Computer Science and Engineering; BBA / 02 / Business Administration;
CIVIL / 03 / Civil Engineering; ENG / 04 / English.

## Tables: users and access

### sec.UserAccount

Purpose: one sign-in account per person. Requirements: FR-SEC-01, FR-SEC-02, FR-SEC-04, FR-FAC-02, FR-ADM-02,
NFR-SEC-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UserName | nvarchar(256) | No | UX | | student: student ID; applicant: the verified mobile number or email (FR-ADM-02); others: chosen by the System Administrator |
| DisplayName | nvarchar(200) | No | IX | | name shown in the header, user list and audit log. Denormalized: repeats the name of a profile where one exists (FR-SEC-07 "who"; open point 3) |
| PasswordHash | nvarchar(200) | Yes | | | salted bcrypt or Argon2 hash (ADR-0009); null until the person sets a password through a reset link |
| PasswordChangedAt | datetimeoffset(0) | Yes | | | |
| Email | nvarchar(256) | Yes | IX | | the person's email, for reset links and notifications. Stored only here: ADM1, STU1 and FAC1 do not repeat it |
| EmailVerifiedAt | datetimeoffset(0) | Yes | | | |
| MobileNumber | nvarchar(20) | Yes | IX | | the person's mobile; stored only here, like the email |
| MobileVerifiedAt | datetimeoffset(0) | Yes | | | |
| Status | nvarchar(30) | No | IX | | PendingVerification, Active, Deactivated |
| ExpiresOn | date | Yes | IX | | last day a guest or external account works (FR-FAC-02) |
| FailedSignInCount | int | No | | | default 0; reset by a successful sign-in |
| LockedUntil | datetimeoffset(0) | Yes | | | end of the 15-minute lock |
| LastSignInAt | datetimeoffset(0) | Yes | | | |
| SecurityStamp | uniqueidentifier | No | | | changes with the password, roles or status, which ends open sessions |

Indexes: `UX_UserAccount_UserName`, `IX_UserAccount_DisplayName`, `IX_UserAccount_Email`,
`IX_UserAccount_MobileNumber`, `IX_UserAccount_Status`, `IX_UserAccount_ExpiresOn` (where not null).
Check constraints: `CK_UserAccount_Status`: the three values above; `CK_UserAccount_FailedSignInCount`: `>= 0`;
`CK_UserAccount_Contact`: an `EmailVerifiedAt` needs an `Email`, and a `MobileVerifiedAt` needs a `MobileNumber`.
Seed data: none through the migration. On first start, when no System Administrator exists, the application creates
one from environment variables, never from a file in the repository.

Accounts are deactivated, never deleted. Email and mobile are not unique, because family members may share them;
sign-in uses `UserName` only, so a shared number can be the user name of one applicant.

A registration with the user name of an account that is still PendingVerification takes that account over: new
password, new code, older tokens void. A number typed by a stranger and never verified is therefore not blocked.

When an applicant's data is anonymised after 2 years (NFR-PRV-03), `UserName` and `DisplayName` are replaced,
`Email` and `MobileNumber` are cleared and the account is deactivated. The row itself stays.

### sec.Role

Purpose: the user classes of Section 3 with their scope. Requirements: FR-SEC-02, FR-SEC-03, FR-SEC-05.
Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(50) | No | UX | | matches the constants in `UA.Framework/Security/Roles.cs` |
| Name | nvarchar(100) | No | UX | | |
| ScopeType | nvarchar(30) | No | | | OwnData, Assignment, Department, Office, Admission, University, Technical |
| GrantedThrough | nvarchar(30) | No | | | Account: given when the account is created; Administrator: given by the System Administrator; Assignment: follows from an assignment record |
| CanBeActing | bit | No | | | 1 for the four roles of FR-SEC-05 |
| RequiresMfa | bit | No | | | 1 for the five roles of FR-SEC-02 |

Indexes: `UX_Role_Code`, `UX_Role_Name`.
Check constraints: `CK_Role_ScopeType`, `CK_Role_GrantedThrough`: the values above.
Seed data (18 rows; Visitor is not an account role):

| Code | ScopeType | GrantedThrough | CanBeActing | RequiresMfa |
|---|---|---|---|---|
| Applicant | OwnData | Account | 0 | 0 |
| Student | OwnData | Account | 0 | 0 |
| Teacher | Assignment | Administrator | 0 | 0 |
| Mentor | Assignment | Assignment | 0 | 0 |
| DepartmentChairman | Department | Administrator | 1 | 0 |
| DepartmentCoordinator | Department | Administrator | 0 | 0 |
| ExaminationCommitteeChairman | Assignment | Assignment | 0 | 1 |
| ExaminationCommitteeMember | Assignment | Assignment | 0 | 0 |
| Examiner | Assignment | Assignment | 0 | 0 |
| Tabulator | Assignment | Assignment | 0 | 0 |
| ControllerOfExaminations | University | Administrator | 1 | 1 |
| ExamOfficeStaff | University | Administrator | 0 | 0 |
| Registrar | University | Administrator | 1 | 1 |
| AdmissionCommittee | Admission | Administrator | 0 | 0 |
| Accountant | University | Administrator | 1 | 1 |
| ClearanceOfficer | Office | Administrator | 0 | 0 |
| WebsiteEditor | Assignment | Administrator | 0 | 0 |
| SystemAdministrator | Technical | Administrator | 0 | 1 |

### sec.UserRole

Purpose: the roles a person holds, with the department where the role has one. Requirements: FR-SEC-03, FR-SEC-04,
SR-04. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UserAccountId | int | No | FK | sec.UserAccount.Id | |
| RoleId | int | No | FK | sec.Role.Id | never a role with `GrantedThrough = Assignment` |
| DepartmentId | int | Yes | FK | aca.Department.Id | required when the role's scope is Department, otherwise null |
| StartDate | date | No | | | |
| EndDate | date | Yes | | | last day of the role; null while open |
| RevokedAt | datetimeoffset(0) | Yes | | | ends the role at once, or cancels one entered by mistake. A role is never deleted |
| RevocationReason | nvarchar(500) | Yes | | | required with `RevokedAt` |

Indexes: `UX_UserRole_UserAccountId_RoleId_DepartmentId` (unique, where `EndDate IS NULL AND RevokedAt IS NULL`),
`IX_UserRole_UserAccountId`, `IX_UserRole_RoleId_DepartmentId`, `IX_UserRole_DepartmentId`.
Check constraints: `CK_UserRole_EndDate`: `EndDate IS NULL OR EndDate >= StartDate`; `CK_UserRole_Revoked`:
`RevokedAt` and `RevocationReason` are both null or both set.
Seed data: none.

A role is in force from `StartDate` to `EndDate`, while `RevokedAt` is null.

Mentor, Examination Committee, Examiner and Tabulator roles are read from the assignment tables (FAC2, EXM1). They
are not copied here, so a role can never disagree with the assignment behind it. The office of a Clearance Officer
comes with STU2, and the pages of a Website Editor with WEB1.

### sec.Permission

Purpose: the actions the permission matrix controls. Requirements: FR-SEC-03, FR-SEC-12. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(100) | No | UX | | `<Module>.<Thing>.<Action>`, for example `SEC.Audit.View` |
| Name | nvarchar(150) | No | | | |
| IsExport | bit | No | | | 1 when the action exports to Excel or PDF |

Indexes: `UX_Permission_Code`.
Check constraints: `CK_Permission_Code`: module prefix.
Seed data: the SEC permissions below. Each later key lists and seeds the permissions of its own module.

### sec.RolePermission

Purpose: the configurable matrix of role against permission. Requirements: FR-SEC-03, FR-SEC-12. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| RoleId | int | No | FK | sec.Role.Id | |
| PermissionId | int | No | FK | sec.Permission.Id | |
| IsAllowed | bit | No | | | no row, or 0, means denied (SR-04) |

Indexes: `UX_RolePermission_RoleId_PermissionId` (unique), `IX_RolePermission_PermissionId`.
Seed data (defaults; the System Administrator can change them):

| Permission | Allowed roles |
|---|---|
| SEC.User.View, SEC.User.Manage | SystemAdministrator |
| SEC.Permission.Manage | SystemAdministrator |
| SEC.ActingAppointment.Manage | SystemAdministrator |
| SEC.Audit.View | SystemAdministrator, Registrar, ControllerOfExaminations (NFR-SEC-06; the Facade refuses any other role) |
| SEC.Audit.Export (export) | SystemAdministrator, Registrar, ControllerOfExaminations |
| SEC.Parameter.View, SEC.Parameter.Manage | the owning roles of Section 13: AdmissionCommittee, Registrar, DepartmentChairman, ControllerOfExaminations, Accountant, SystemAdministrator. Each changes only the parameters it owns |
| SEC.Approval.View, SEC.Approval.Record | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator, Accountant, AdmissionCommittee, SystemAdministrator |
| SEC.Notice.Edit | Registrar, ControllerOfExaminations, AdmissionCommittee, DepartmentChairman, DepartmentCoordinator, WebsiteEditor |
| SEC.Notice.Approve | Registrar, ControllerOfExaminations, DepartmentChairman |
| SEC.Dashboard.View | Registrar, ControllerOfExaminations, DepartmentChairman, Accountant |
| SEC.Template.Manage | SystemAdministrator |
| SEC.Import.Run | SystemAdministrator |
| SEC.Backup.View, SEC.Backup.Run | SystemAdministrator |
| SEC.Job.View | SystemAdministrator (everyone sees their own jobs) |
| SEC.Incident.Manage | SystemAdministrator |

### sec.ActingAppointment

Purpose: a user holds the Registrar, Controller, Chairman or Accountant role for a date range, on a written order.
Requirements: FR-SEC-05, BR-41. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UserAccountId | int | No | FK | sec.UserAccount.Id | the acting user, who signs in with their own account |
| RoleId | int | No | FK | sec.Role.Id | only a role with `CanBeActing = 1` |
| DepartmentId | int | Yes | FK | aca.Department.Id | required for the Chairman role, otherwise null |
| StartDate | date | No | | | |
| EndDate | date | No | IX | | last day; the role ends by itself after it |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | the written order |
| RevokedAt | datetimeoffset(0) | Yes | | | ends the appointment at once, or cancels an upcoming one |
| RevocationReason | nvarchar(500) | Yes | | | required with `RevokedAt` |

Indexes: `IX_ActingAppointment_UserAccountId_EndDate`, `IX_ActingAppointment_RoleId_DepartmentId`,
`IX_ActingAppointment_DepartmentId`, `IX_ActingAppointment_StartDate`, `IX_ActingAppointment_EndDate`,
`IX_ActingAppointment_ApprovalRecordId`.
Check constraints: `CK_ActingAppointment_EndDate`: `EndDate >= StartDate`; `CK_ActingAppointment_Revoked`:
`RevokedAt` and `RevocationReason` are both null or both set.
Seed data: none.

Whether an appointment is upcoming, running, ended or revoked is read from its dates and not stored.

### sec.VerificationToken

Purpose: password reset links and one-time codes. Requirements: FR-SEC-01, FR-SEC-02, FR-ADM-02, NFR-INT-10.
Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UserAccountId | int | No | FK | sec.UserAccount.Id | an applicant's account exists as PendingVerification first |
| Purpose | nvarchar(30) | No | | | PasswordReset, EmailVerification, MobileVerification, SignIn |
| Destination | nvarchar(256) | No | | | the address or number it was sent to, as it was then |
| TokenHash | nvarchar(128) | Yes | IX | | hash only; null until the message is sent |
| ExpiresAt | datetimeoffset(0) | Yes | | | 30 minutes for a reset link, 10 minutes for a code |
| AttemptCount | int | No | | | default 0; a code is refused after 5 attempts |
| UsedAt | datetimeoffset(0) | Yes | | | a token works once |

Indexes: `IX_VerificationToken_UserAccountId_Purpose`, `IX_VerificationToken_TokenHash` (where not null),
`IX_VerificationToken_CreatedAt` (clean-up).
Check constraints: `CK_VerificationToken_Purpose`; `CK_VerificationToken_AttemptCount`: `BETWEEN 0 AND 5`;
`CK_VerificationToken_Issued`: `TokenHash` and `ExpiresAt` are both null or both set.
Seed data: none.

The sender creates the code at the moment it sends the message and stores only its hash. The queue therefore never
holds a readable code.

Tokens are deleted after 1 year, after the deliveries that refer to them, because they hold contact data
(open point 12).

## Tables: approvals

### sec.ApprovingBody

Purpose: the bodies and offices whose paper decisions are recorded. Requirements: BR-41, Section 2.3.
Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(10) | No | UX | | the DEPT part of the reference when the decision is not a department's |
| Name | nvarchar(100) | No | UX | | |
| IsDepartmental | bit | No | | | 1 when each department has its own |

Indexes: `UX_ApprovingBody_Code`, `UX_ApprovingBody_Name`.
Seed data: SYN Syndicate; AC Academic Council; REG Registrar; COE Controller of Examinations; ADC Admission
Committee; UMC Unfair Means Committee; ACC Accounts Office; CHR Department Chairman (departmental); ACOM Academic
Committee (departmental); EXC Examination Committee (departmental).

### sec.ApprovalType

Purpose: the kinds of decision. Requirements: BR-41, FR-SEC-09. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(10) | No | UX | | the TYPE part of the reference |
| Name | nvarchar(150) | No | UX | | |
| IsActive | bit | No | | | default 1 |

Indexes: `UX_ApprovalType_Code`, `UX_ApprovalType_Name`.
Seed data: ACT Acting appointment; PAR Parameter change; CUR Curriculum version; EQV Course equivalence;
ADEQ Admission equivalence; SECT Section change; EXA Excused absence; MKUP Make-up test; STAT Student status
change; RECO Student record change; READ Readmission; COMM Examination Committee; CORR Result correction;
UFM Unfair means decision; FEE Fee approval; REF Refund; WAIV Free studentship; CONF Degree conferment;
ORD Other order.

### sec.ApprovalRecord

Purpose: one decision taken on paper. Requirements: FR-SEC-09, SR-14, BR-41, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ReferenceNo | nvarchar(40) | No | UX | | DEPT-TYPE-YYYY-NNNN, as written on the paper |
| ApprovalTypeId | int | No | FK | sec.ApprovalType.Id | the Facade checks that it agrees with the TYPE part |
| ApprovingBodyId | int | No | FK | sec.ApprovingBody.Id | the approver |
| DepartmentId | int | Yes | FK | aca.Department.Id | required when the body is departmental, otherwise null |
| ApproverName | nvarchar(200) | Yes | | | the person who signed |
| DecisionDate | date | No | IX | | |
| Subject | nvarchar(500) | No | | | one line on what was decided |
| ScannedDocumentId | int | Yes | FK | sec.UploadedDocument.Id | optional scanned copy |
| SupersedesId | int | Yes | FK | sec.ApprovalRecord.Id | the wrong record that this one corrects |
| CorrectionReason | nvarchar(500) | Yes | | | required with `SupersedesId` |
| IsCurrent | bit | No | | | 0 once corrected. Denormalized: needed for the filtered unique index on the current version (BR-41, versioning pattern) |

Indexes: `UX_ApprovalRecord_ReferenceNo` (unique, where `IsCurrent = 1`), `UX_ApprovalRecord_SupersedesId`
(unique, where not null), `IX_ApprovalRecord_ReferenceNo`, `IX_ApprovalRecord_ApprovalTypeId_DecisionDate`,
`IX_ApprovalRecord_ApprovingBodyId`, `IX_ApprovalRecord_DepartmentId`, `IX_ApprovalRecord_DecisionDate`,
`IX_ApprovalRecord_ScannedDocumentId`.
Check constraints: `CK_ApprovalRecord_ReferenceNo`:
`ReferenceNo LIKE '%_-%_-[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]'`; `CK_ApprovalRecord_Correction`:
`SupersedesId` and `CorrectionReason` are both null or both set.
Seed data: none.

A record is never edited, except that its `IsCurrent` flag is cleared when a correction is saved. It is linked to
what it authorises by the `ApprovalRecordId` column on the authorised table.

## Tables: audit and incidents

### sec.AuditEntry

Purpose: who did what, and when. Requirements: FR-SEC-05, FR-SEC-07, FR-SEC-12, SR-13, NFR-SEC-06, NFR-PRV-01.
Audited: no (append-only).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OccurredAt | datetimeoffset(0) | No | IX | | |
| UserAccountId | int | Yes | FK | sec.UserAccount.Id | the person who acted, also when a background job did the work for them; null only for scheduled system jobs |
| ActingAppointmentId | int | Yes | FK | sec.ActingAppointment.Id | set when the user acted through it: "acting for" |
| ModuleCode | nvarchar(3) | No | IX | | the module in which the action was taken; not always the module of the table |
| Action | nvarchar(30) | No | | | Created, Updated, Viewed, Exported |
| EntityName | nvarchar(128) | No | IX | | `schema.Table`, or the report code for an export |
| EntityKey | nvarchar(50) | Yes | IX | | key of the row, as text; null for an export of many rows |
| Summary | nvarchar(500) | Yes | | | for example the reason, or the filters and row count of an export |
| SourceAddress | nvarchar(45) | Yes | | | IP address |

Indexes: `IX_AuditEntry_OccurredAt`, `IX_AuditEntry_UserAccountId_OccurredAt`,
`IX_AuditEntry_ModuleCode_OccurredAt`, `IX_AuditEntry_EntityName_EntityKey`,
`IX_AuditEntry_ActingAppointmentId` (where not null).
Check constraints: `CK_AuditEntry_ModuleCode`: `IN ('ADM','STU','ACA','EXM','FIN','FAC','SEC','WEB')`;
`CK_AuditEntry_Action`: the values above.
Trigger: `TR_AuditEntry_AppendOnly` refuses every UPDATE and DELETE.
Seed data: none.

`EntityName` and `EntityKey` can point to any table, so they cannot be a foreign key. This is the one deliberate
exception to "a foreign key for every reference".

### sec.AuditEntryChange

Purpose: the old and new value of each changed field. Requirements: FR-SEC-07, NFR-PRV-02. Audited: no
(append-only).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AuditEntryId | int | No | FK | sec.AuditEntry.Id | |
| FieldName | nvarchar(128) | No | | | |
| OldValue | nvarchar(max) | Yes | | | |
| NewValue | nvarchar(max) | Yes | | | |

Indexes: `UX_AuditEntryChange_AuditEntryId_FieldName` (unique).
Trigger: `TR_AuditEntryChange_AppendOnly` refuses every UPDATE and DELETE.
Seed data: none.

Some fields are logged as "changed", without the value, because an append-only row can never be anonymised:
password and token hashes; encrypted fields (NID, birth registration number); `UserName`, `DisplayName`, `Email`
and `MobileNumber` of an account; and the personal fields of applicants (NFR-PRV-02, NFR-PRV-03).

### sec.SecurityIncident

Purpose: security incidents with time, cause and action. Requirements: NFR-PRV-05. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| OccurredAt | datetimeoffset(0) | No | IX | | |
| Severity | nvarchar(30) | No | | | Low, Medium, High, Critical |
| Cause | nvarchar(500) | No | | | |
| ActionTaken | nvarchar(1000) | Yes | | | filled in by the System Administrator |
| UserAccountId | int | Yes | FK | sec.UserAccount.Id | the account concerned, if any |
| SourceAddress | nvarchar(45) | Yes | | | |
| AlertedAt | datetimeoffset(0) | Yes | | | when the System Administrator was alerted; shows the 15-minute limit |
| ResolvedAt | datetimeoffset(0) | Yes | | | |

Indexes: `IX_SecurityIncident_OccurredAt`, `IX_SecurityIncident_Severity_OccurredAt`,
`IX_SecurityIncident_UserAccountId`.
Check constraints: `CK_SecurityIncident_Severity`; `CK_SecurityIncident_Resolved`: a resolved incident has an
`ActionTaken`.
Seed data: none.

## Tables: configuration

### sec.ConfigurationParameter

Purpose: the definition of each single-value parameter of Section 13. Requirements: FR-SEC-08, SR-03, BR-01,
NFR-MNT-01. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(100) | No | UX | | for example `ACA.SectionSize` |
| Name | nvarchar(200) | No | | | |
| DataType | nvarchar(30) | No | | | Integer, Decimal, Text |
| Unit | nvarchar(30) | Yes | | | days, %, credits, ... |
| MinValue | decimal(18,2) | Yes | | | for example 75 for the collegiate threshold (BR-11) |
| MaxValue | decimal(18,2) | Yes | | | |
| OwnerRoleId | int | No | FK | sec.Role.Id | the role that changes it |
| AuthorityBodyId | int | Yes | FK | sec.ApprovingBody.Id | when set, a change needs an approval reference from this body |
| AppliesFrom | nvarchar(30) | No | | | NextSemester, NextBatch, Immediately (see Q-06) |
| IsPerDepartment | bit | No | | | 1 when a department may have its own value |
| RequirementId | nvarchar(20) | No | | | the rule it belongs to |

Indexes: `UX_ConfigurationParameter_Code`, `IX_ConfigurationParameter_OwnerRoleId`,
`IX_ConfigurationParameter_AuthorityBodyId`.
Check constraints: `CK_ConfigurationParameter_Code`: module prefix; `CK_ConfigurationParameter_DataType`,
`CK_ConfigurationParameter_AppliesFrom`; `CK_ConfigurationParameter_Range`: `MinValue <= MaxValue` when both are
set.
Seed data: see "Seeded parameters" below.

### sec.ConfigurationParameterValue

Purpose: the versions of each value. Requirements: FR-SEC-08, SR-03, BR-42, NFR-DAT-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ConfigurationParameterId | int | No | FK | sec.ConfigurationParameter.Id | |
| DepartmentId | int | Yes | FK | aca.Department.Id | null: the university default |
| VersionNo | int | No | | | 1, 2, 3 ... per parameter and department |
| Value | nvarchar(200) | No | | | checked against the data type and range in the Facade |
| EffectiveFrom | date | No | | | 1 January or 1 July for a semester, 1 January of the admission year for a batch |
| SupersedesId | int | Yes | FK | sec.ConfigurationParameterValue.Id | a version with the same `EffectiveFrom` that this one replaces before it takes effect |
| IsCurrent | bit | No | | | 0 once replaced in that way. Denormalized: needed for the filtered unique index (FR-SEC-08, versioning pattern) |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | required when the parameter has an authority body |
| Reason | nvarchar(500) | Yes | | | |

Indexes: `UX_ConfigurationParameterValue_Version` (unique on ConfigurationParameterId, DepartmentId, VersionNo, no filter),
`UX_ConfigurationParameterValue_Effective` (unique on ConfigurationParameterId, DepartmentId, EffectiveFrom, where
`IsCurrent = 1`), `UX_ConfigurationParameterValue_SupersedesId` (unique, where not null),
`IX_ConfigurationParameterValue_DepartmentId`, `IX_ConfigurationParameterValue_ApprovalRecordId`.
Check constraints: `CK_ConfigurationParameterValue_VersionNo`: `>= 1`.
Seed data: version 1 of every parameter, university default, effective from 2000-01-01, so that it also covers
the imported batches.

The value in force on a date is the current row with the latest `EffectiveFrom` on or before it, first for the
department and then for the university. Older versions stay readable, so a past result can be recalculated.

#### Seeded parameters

Batch means the change applies from the next batch, Semester from the next semester.

| Code | Default | Unit | Changed by (authority) | Applies from | Per department | Rule |
|---|---|---|---|---|---|---|
| ADM.SeatsPerIntake | 120 | seats | AdmissionCommittee | Batch | Yes | BR-03 |
| ADM.ApplicantRetentionYears | 2 | years | Registrar | Semester | No | NFR-PRV-03 |
| ACA.SectionSize | 40 | students | Registrar | Batch | Yes | BR-03 |
| ACA.SectionOverflowTolerance | 5 | students | Registrar | Semester | Yes | BR-03 |
| ACA.MaximumDurationYears | 7 | years | Registrar (Academic Council) | Batch | No | BR-02 |
| ACA.SemesterCreditsMin | 15 | credits | DepartmentChairman (Academic Council) | Batch | Yes | BR-06 |
| ACA.SemesterCreditsMax | 25 | credits | DepartmentChairman (Academic Council) | Batch | Yes | BR-06 |
| ACA.ProgramCreditsMin | 140 | credits | DepartmentChairman (Academic Council) | Batch | Yes | BR-06 |
| ACA.RegistrationDays | 5 | working days | Registrar | Semester | No | BR-09 |
| ACA.LateRegistrationDays | 5 | working days | Registrar | Semester | No | BR-09 |
| ACA.LastRegistrationDay | 15 | working days | Registrar | Semester | No | BR-09 |
| ACA.ExcusedAbsenceWeeks | 3 | weeks | Registrar | Semester | No | BR-10 |
| ACA.CollegiateThreshold | 75 (minimum 75) | % | DepartmentChairman | Semester | Yes | BR-11 |
| ACA.DisCollegiateThreshold | 60 | % | DepartmentChairman | Semester | Yes | BR-11 |
| EXM.ClassTestsHeld | 4 | tests | DepartmentChairman | Semester | Yes | BR-13 |
| EXM.ClassTestsCounted | 3 | tests | DepartmentChairman | Semester | Yes | BR-13 |
| EXM.ClassTestsHeldSmallCourse | 3 | tests | DepartmentChairman | Semester | Yes | BR-13 |
| EXM.ClassTestsCountedSmallCourse | 2 | tests | DepartmentChairman | Semester | Yes | BR-13 |
| EXM.RetakeAttempts | 2 | attempts | Registrar | Semester | No | BR-19 |
| EXM.ImprovementGradeLimit | C+ | grade | Registrar | Semester | No | BR-20 |
| EXM.ImprovementCreditLimit | 20 | credits | Registrar | Semester | No | BR-20 |
| EXM.SpecialExamCreditLimit | 15 | credits | ControllerOfExaminations | Semester | No | BR-21 |
| EXM.SpecialExamWindowMonths | 3 | months | ControllerOfExaminations | Semester | No | BR-21 |
| EXM.ThirdExaminerTrigger | 20 | % | ControllerOfExaminations | Semester | No | BR-31 |
| EXM.TabulatorsPerCommittee | 2 | persons | ControllerOfExaminations | Semester | No | BR-32 |
| EXM.ResultSubmissionDays | 30 | days | ControllerOfExaminations | Semester | No | BR-32 |
| EXM.MakeUpDaysMin | 2 | days | ControllerOfExaminations | Semester | No | BR-34 |
| EXM.MakeUpDaysMax | 3 | days | ControllerOfExaminations | Semester | No | BR-34 |
| EXM.RescrutinyWindowDays | 15 | working days | ControllerOfExaminations | Semester | No | BR-36 |
| EXM.CoAttainmentTarget | 60 | % | DepartmentChairman | Semester | Yes | FR-EXM-28 |
| STU.PromotionYear1Gpa | 2.00 | GPA | Registrar (Academic Council) | Batch | No | BR-23 |
| STU.PromotionYear2Cgpa | 2.25 | CGPA | Registrar (Academic Council) | Batch | No | BR-23 |
| STU.PromotionYear3Cgpa | 2.50 | CGPA | Registrar (Academic Council) | Batch | No | BR-23 |
| STU.ReadmissionsAllowed | 2 | times | Registrar | Semester | No | BR-24 |
| STU.MedicalCaseDeadlineDays | 8 | working days | Registrar | Semester | No | BR-24 |
| STU.GraduationCgpa | 2.50 | CGPA | Registrar (Academic Council) | Batch | No | BR-25 |
| STU.DistinctionCgpa | 3.75 | CGPA | Registrar (Academic Council) | Batch | No | BR-25 |
| FAC.GuestAccountExpiryDays | 30 | days | SystemAdministrator | Semester | No | FR-FAC-02 |
| SEC.SessionTimeoutMinutes | 30 | minutes | SystemAdministrator | Semester (Q-06) | No | FR-SEC-01 |
| SEC.LockoutFailedAttempts | 5 | attempts | SystemAdministrator | Semester (Q-06) | No | FR-SEC-01 |
| SEC.LockoutMinutes | 15 | minutes | SystemAdministrator | Semester (Q-06) | No | FR-SEC-01 |
| SEC.SessionLimitHours | 8 (1 to 8) | hours | SystemAdministrator | Immediately | No | FR-SEC-01 (Q-25) |

Q-06 was answered on 2026-12-20: the three `SEC.*` parameters apply at once (`AppliesFrom = Immediately`). The migration
`SEC1_ImmediateSecurityParameters` changes these three seed rows; no table changes.

Q-25 was answered on 2026-12-22: a session also ends a configured time after the sign-in, even when the user stays active.
The migration `SEC1_SessionLimit` adds the seed row `SEC.SessionLimitHours` (default 8, from 1 to 8, applies at once);
no table changes. Q-24 keeps the session timeout without activity at 30 minutes, which is also its highest value.

Parameters of Section 13 that are a list or a table, not one value, get their own versioned tables in the module
that uses them:

| Section 13 parameter | Designed in |
|---|---|
| Attendance marks scale | ACA2 (FR-ACA-15 uses it in Release 2) |
| Grading scale | EXM1 |
| Theory and sessional mark schemes | ACA1: versioned, per department and course type (FR-EXM-11), because curriculum courses refer to them (FR-ACA-02) |
| Eligibility rules and admission units | ADM1 |
| Fee types and amounts | FIN1 |
| Clearance offices | STU2 |

## Tables: notices and notifications

### sec.Notice

Purpose: the notice itself; everything that can be edited is in its versions. Requirements: FR-SEC-10, FR-WEB-03,
FR-WEB-07. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| WithdrawnAt | datetimeoffset(0) | Yes | | | set to take the notice down; a notice is never deleted |

Indexes: none beyond the primary key.
Seed data: none.

### sec.NoticeVersion

Purpose: every version of a notice and its approval. Requirements: FR-SEC-06, FR-SEC-10, FR-WEB-03, FR-WEB-07,
BR-43. Audited: yes (`CreatedBy` is the author).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| NoticeId | int | No | FK | sec.Notice.Id | |
| VersionNo | int | No | | | |
| Title | nvarchar(300) | No | | | |
| Body | nvarchar(max) | No | | | |
| DepartmentId | int | Yes | FK | aca.Department.Id | null: university-wide |
| IsPublic | bit | No | | | 1: also shown on the website |
| ExpiresOn | date | Yes | | | last day shown; null: no end |
| Status | nvarchar(30) | No | IX | | Draft, PendingApproval, Published, Rejected, Replaced |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | who approved or rejected it; never the author |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionNote | nvarchar(500) | Yes | | | required when rejected |
| PublishedAt | datetimeoffset(0) | Yes | IX | | |

Indexes: `UX_NoticeVersion_NoticeId_VersionNo` (unique), `UX_NoticeVersion_Published` (unique on NoticeId, where
`Status = 'Published'`), `IX_NoticeVersion_Status_PublishedAt`, `IX_NoticeVersion_DepartmentId_Status`,
`IX_NoticeVersion_DecidedBy`.
Check constraints: `CK_NoticeVersion_Status`; `CK_NoticeVersion_NotOwnApproval`:
`DecidedBy IS NULL OR DecidedBy <> CreatedBy` (BR-43); `CK_NoticeVersion_PublicApproved`:
`IsPublic = 0 OR Status NOT IN ('Published','Replaced') OR DecidedBy IS NOT NULL`;
`CK_NoticeVersion_Decided`: `DecidedBy` and `DecidedAt` are both null or both set; `CK_NoticeVersion_Rejected`: a
rejected version has `DecidedBy` and `DecisionNote`; `CK_NoticeVersion_Published`: a published or replaced version
has `PublishedAt`.
Seed data: none.

An approved change publishes the new version and sets the old one to Replaced in one transaction. The versions are
ordered by `VersionNo` under one notice, so `SupersedesId` is not needed.

### sec.NotificationEvent

Purpose: the events that send a message. Requirements: SR-16, FR-SEC-15, Section 12.2. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(100) | No | UX | | `<Module>.<Name>`, for example `EXM.AdmitCardReady` |
| Name | nvarchar(200) | No | | | |

Indexes: `UX_NotificationEvent_Code`.
Check constraints: `CK_NotificationEvent_Code`: module prefix.
Seed data (49 rows; the codes below take the prefix of their line). A row of Section 12.2 that names several messages becomes several events, because each needs
its own text:

- ADM: ApplicationSubmitted, ApplicationPaid, ApplicationIneligible, EquivalenceApproved, EquivalenceRefused,
  AdmitCardReady, TestResultPublished, Allocated, Migrated, SeatLost, AdmissionFeeDeadlineNear, AdmissionConfirmed.
- STU: StudentIdCreated, PromotionFailed, ReadmissionPlaced, StatusChanged, ClearanceGiven, ClearanceRefused,
  SevenYearLimitWarning.
- ACA: RegistrationOpened, RegistrationConfirmed, RegistrationBlocked, AttendanceNonCollegiate,
  AttendanceDisCollegiate, RoutinePublished, RoutineChanged.
- EXM: EntryFormOpened, AdmitCardReady, AdmitCardBlocked, RoutinePublished, RoutineChanged, SeatPlanPublished,
  SeatPlanChanged, DutyAssigned, MarksReturned, ThirdExaminerAssigned, ResultPublished, ResultCorrected.
- FIN: DueCreated, DueDateNear, PaymentReceived, RefundRecorded.
- SEC: ActingAppointmentStarted, ActingAppointmentEnded, AccountCreated, PasswordResetRequested, VerificationCode,
  NoticePublished, SecurityAlert. The last five are not in Section 12.2, but FR-SEC-01, FR-SEC-04, FR-SEC-10 and
  NFR-PRV-05 need them.

### sec.NotificationTemplate

Purpose: the text of each event per channel. Requirements: FR-SEC-15, SR-16, NFR-PRV-04. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| NotificationEventId | int | No | FK | sec.NotificationEvent.Id | |
| Channel | nvarchar(30) | No | | | InApp, Email, Sms |
| Subject | nvarchar(200) | Yes | | | title; null for SMS |
| Body | nvarchar(max) | No | | | with placeholders such as `{{StudentName}}` |
| IsEnabled | bit | No | | | off: this channel is not used for the event. The in-app channel cannot be off (NFR-INT-08) |

Indexes: `UX_NotificationTemplate_NotificationEventId_Channel` (unique).
Check constraints: `CK_NotificationTemplate_Channel`; `CK_NotificationTemplate_Subject`: `Subject` is set unless
the channel is Sms; `CK_NotificationTemplate_InAppEnabled`: `Channel <> 'InApp' OR IsEnabled = 1`.
Seed data: an in-app and an email template for each event, enabled. An SMS template for each event, disabled until
an SMS provider is chosen (Q-02), except VerificationCode and PasswordResetRequested: without them nobody could
register or reset a password by mobile. Until then the fake SMS adapter handles them.

The email template of `SEC.NoticePublished` also holds the text of the notice (`{{NoticeText}}`), because FR-SEC-10 sends the
notice by email. The migration `SEC1_NoticeEmailText` changes this one seed row; no table changes.

The Facade refuses an SMS template that has a marks, grade or amount placeholder (NFR-PRV-04).

### sec.Notification

Purpose: one message to one user; it is also the in-app notice. Requirements: SR-16, FR-SEC-10, NFR-INT-08,
NFR-INT-09. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| RecipientId | int | No | FK | sec.UserAccount.Id | |
| NotificationEventId | int | No | FK | sec.NotificationEvent.Id | |
| EventKey | nvarchar(150) | No | UX | | identifies the occurrence, for example `Result:123:v2`, so it is never sent twice |
| Title | nvarchar(200) | No | | | Denormalized: text as shown at that time (NFR-INT-09) |
| Body | nvarchar(max) | No | | | Denormalized: as above |
| LinkPath | nvarchar(500) | Yes | | | page to open, inside the UAS |
| ReadAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_Notification_RecipientId_NotificationEventId_EventKey` (unique),
`IX_Notification_RecipientId_CreatedAt`, `IX_Notification_RecipientId_Unread` (RecipientId, where
`ReadAt IS NULL`), `IX_Notification_NotificationEventId`, `IX_Notification_CreatedAt` (1-year clean-up).
Seed data: none.

### sec.NotificationDelivery

Purpose: the email and SMS queue, with the delivery status of each message. Requirements: SR-16, NFR-INT-07 to
NFR-INT-09. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| NotificationId | int | No | FK | sec.Notification.Id | |
| Channel | nvarchar(30) | No | | | Email, Sms |
| Destination | nvarchar(256) | No | | | address or number at that time |
| Subject | nvarchar(200) | Yes | | | Denormalized: text as sent (NFR-INT-09) |
| Body | nvarchar(max) | No | | | Denormalized: as above; a code or reset link stays a placeholder |
| VerificationTokenId | int | Yes | FK | sec.VerificationToken.Id | set when the message carries a code or link |
| Status | nvarchar(30) | No | | | Queued, Sending, Sent, Failed |
| AttemptCount | int | No | | | default 0; the first try and 3 retries after 5, 15 and 60 minutes |
| NextAttemptAt | datetimeoffset(0) | Yes | | | |
| SentAt | datetimeoffset(0) | Yes | | | |
| ProviderMessageId | nvarchar(100) | Yes | | | |
| LastError | nvarchar(1000) | Yes | | | |

Indexes: `UX_NotificationDelivery_NotificationId_Channel` (unique), `IX_NotificationDelivery_Queue`
(NextAttemptAt, where `Status = 'Queued'`), `IX_NotificationDelivery_Status_CreatedAt`,
`IX_NotificationDelivery_VerificationTokenId` (where not null).
Check constraints: `CK_NotificationDelivery_Channel`, `CK_NotificationDelivery_Status`;
`CK_NotificationDelivery_AttemptCount`: `BETWEEN 0 AND 4`; `CK_NotificationDelivery_Sent`: a Sent row has `SentAt`.
Seed data: none.

Notifications and deliveries are deleted after 1 year (Section 11.3). They are not protected history.

## Tables: jobs, imports and backups

### sec.BackgroundJob

Purpose: the state and progress of each long job. Requirements: SR-15, SR-24, FR-SEC-05, FR-SEC-07, ADR-0007.
Audited: yes (`CreatedBy` asked for the job, `CreatedAt` is when it was queued).

A job runs as the user who asked for it: the rows it writes carry that user in `CreatedBy`, and its audit entries
carry the user and the acting appointment. The BR-43 checks therefore also hold for work done by a job.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| JobType | nvarchar(100) | No | IX | | |
| ActingAppointmentId | int | Yes | FK | sec.ActingAppointment.Id | set when the job was asked for through it |
| Parameters | nvarchar(max) | Yes | | | input as JSON; read only by the job, never filtered or reported |
| DeduplicationKey | nvarchar(200) | Yes | UX | | stops the same job being queued twice |
| Status | nvarchar(30) | No | IX | | Queued, Running, Completed, Failed |
| ProgressPercent | decimal(5,2) | No | | | default 0 |
| StartedAt | datetimeoffset(0) | Yes | | | |
| FinishedAt | datetimeoffset(0) | Yes | | | |
| HeartbeatAt | datetimeoffset(0) | Yes | | | an old value shows a job cut off by a restart |
| AttemptCount | int | No | | | default 0 |
| ErrorMessage | nvarchar(2000) | Yes | | | cause and recovery step, for the user |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a validation or import job |
| ResultDocumentId | int | Yes | FK | sec.UploadedDocument.Id | a generated report or export |

Indexes: `UX_BackgroundJob_DeduplicationKey` (unique, where `DeduplicationKey IS NOT NULL AND Status IN
('Queued','Running')`), `IX_BackgroundJob_Status_CreatedAt`, `IX_BackgroundJob_JobType_CreatedAt`,
`IX_BackgroundJob_CreatedBy_CreatedAt` ("my jobs"), `IX_BackgroundJob_ActingAppointmentId` (where not null),
`IX_BackgroundJob_ImportBatchId`, `IX_BackgroundJob_ResultDocumentId`.
Check constraints: `CK_BackgroundJob_Status`; `CK_BackgroundJob_ProgressPercent`:
`BETWEEN 0 AND 100`; `CK_BackgroundJob_Failed`: a Failed job has an `ErrorMessage`.
Seed data: none.

Job rows are deleted after 1 year (Section 11.3). The clean-up also purges the GeneratedReport file of a deleted
job when no other table refers to it.

### sec.ImportBatch

Purpose: one uploaded import file and its outcome. Requirements: FR-SEC-14, SR-18, SR-24. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ImportType | nvarchar(30) | No | IX | | Curriculum, Batch, Section, Student, CourseResult, OpeningBalance, AdmissionTestMark, InCourseMark |
| SourceDocumentId | int | No | FK | sec.UploadedDocument.Id | the Excel or CSV file |
| Status | nvarchar(30) | No | | | Uploaded, Validated, Rejected, Imported, Failed |
| TotalRows | int | Yes | | | rows read from the file; null until validated |
| ImportedAt | datetimeoffset(0) | Yes | | | |

Indexes: `IX_ImportBatch_ImportType_CreatedAt`, `IX_ImportBatch_Status_CreatedAt`,
`IX_ImportBatch_SourceDocumentId`.
Check constraints: `CK_ImportBatch_ImportType`, `CK_ImportBatch_Status`; `CK_ImportBatch_TotalRows`: `>= 0`;
`CK_ImportBatch_Imported`: an Imported row has `ImportedAt`.
Seed data: none.

Nothing is saved from a file that has an error, so the number imported always equals `TotalRows`. Tables that
receive migrated rows add an `ImportBatchId` foreign key in their own key, which marks the row as Migrated.

### sec.ImportError

Purpose: the error report of an import. Requirements: SR-18, SR-24. Audited: no (append-only).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ImportBatchId | int | No | FK | sec.ImportBatch.Id | |
| RowNo | int | No | | | row in the file |
| ColumnName | nvarchar(100) | Yes | | | null when the whole row is wrong |
| RejectedValue | nvarchar(500) | Yes | | | |
| Message | nvarchar(500) | No | | | cause and correction (NFR-USA-04) |

Indexes: `IX_ImportError_ImportBatchId_RowNo`.
Check constraints: `CK_ImportError_RowNo`: `>= 1`.
Seed data: none.

### sec.BackupRun

Purpose: each backup and where it stands. Requirements: FR-SEC-13, NFR-AVL-02, NFR-AVL-03. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Kind | nvarchar(30) | No | IX | | Full, Log |
| StartedAt | datetimeoffset(0) | No | IX | | |
| FinishedAt | datetimeoffset(0) | Yes | | | |
| Status | nvarchar(30) | No | | | Running, Succeeded, Failed |
| FileName | nvarchar(260) | No | UX | | |
| SizeBytes | bigint | Yes | | | |
| IsEncrypted | bit | No | | | |
| OffsiteCopiedAt | datetimeoffset(0) | Yes | | | null: not yet copied off-site |
| KeepAs | nvarchar(30) | Yes | | | Daily, Monthly: the retention set of a full backup |
| RemovedAt | datetimeoffset(0) | Yes | | | when the file was removed under the retention rule |
| ErrorMessage | nvarchar(2000) | Yes | | | |

Indexes: `UX_BackupRun_FileName`, `IX_BackupRun_Kind_StartedAt`, `IX_BackupRun_Status_StartedAt`.
Check constraints: `CK_BackupRun_Kind`, `CK_BackupRun_Status`; `CK_BackupRun_KeepAs`: a Full backup is Daily or
Monthly, and a Log backup has null; `CK_BackupRun_Failed`: a Failed run has an `ErrorMessage`.
Seed data: none.

### sec.RestoreRun

Purpose: restores, including the quarterly test. Requirements: FR-SEC-13, NFR-AVL-02, NFR-AVL-03. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| BackupRunId | int | No | FK | sec.BackupRun.Id | the full backup restored |
| Purpose | nvarchar(30) | No | | | Test, Recovery |
| StartedAt | datetimeoffset(0) | No | IX | | |
| FinishedAt | datetimeoffset(0) | Yes | | | with `StartedAt`, shows the 8-hour limit |
| Status | nvarchar(30) | No | | | Running, Succeeded, Failed |
| RestoredTo | datetimeoffset(0) | Yes | | | the point in time reached with the log backups; shows the 1-hour recovery point |
| Notes | nvarchar(1000) | Yes | | | |

Indexes: `IX_RestoreRun_BackupRunId`, `IX_RestoreRun_Purpose_StartedAt`.
Check constraints: `CK_RestoreRun_Purpose`, `CK_RestoreRun_Status`; `CK_RestoreRun_RestoredTo`: a Succeeded run
has `RestoredTo`.
Seed data: none.

## Tables: documents

### sec.DocumentCategory

Purpose: the kinds of file, with a size limit. Requirements: SR-20, NFR-PRV-01. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(50) | No | UX | | |
| Name | nvarchar(100) | No | | | |
| MaxSizeKb | int | No | | | |
| IsPersonalData | bit | No | | | 1: every access is logged (NFR-PRV-01) |

Indexes: `UX_DocumentCategory_Code`.
Check constraints: `CK_DocumentCategory_MaxSizeKb`: `> 0`.
Seed data: see the next table.

### sec.DocumentCategoryFileType

Purpose: the file types each category accepts. Requirements: SR-20. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DocumentCategoryId | int | No | FK | sec.DocumentCategory.Id | |
| ContentType | nvarchar(100) | No | | | MIME type, checked against the file content |
| IsAllowed | bit | No | | | 0 stops new uploads and keeps old files valid |

Indexes: `UX_DocumentCategoryFileType_DocumentCategoryId_ContentType` (unique constraint; `sec.UploadedDocument`
refers to it).
Seed data (limits are proposals, see open point 7):

| Category | Limit | Types | Personal data |
|---|---|---|---|
| Photo | 500 KB | JPEG, PNG | Yes |
| Signature | 200 KB | JPEG, PNG | Yes |
| ApprovalScan | 5 MB | PDF, JPEG, PNG | Yes |
| CertificateScan | 5 MB | PDF, JPEG, PNG | Yes |
| MedicalCertificate | 5 MB | PDF, JPEG, PNG | Yes |
| ImportFile | 20 MB | XLSX, CSV | Yes |
| GeneratedReport | 100 MB | PDF, XLSX, CSV | Yes |

### sec.UploadedDocument

Purpose: one stored file; the file itself is in the encrypted file store. Requirements: SR-20, FR-SEC-09,
NFR-SEC-04, NFR-PRV-01, NFR-PRV-03. Audited: yes (`CreatedBy` uploaded it).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DocumentCategoryId | int | No | FK | sec.DocumentCategoryFileType | composite key with ContentType |
| ContentType | nvarchar(100) | No | FK | sec.DocumentCategoryFileType | composite key with DocumentCategoryId |
| FileName | nvarchar(260) | No | | | original name; replaced with a neutral one when the file is purged |
| StorageKey | nvarchar(260) | No | UX | | random path in the file store, never the original name |
| SizeBytes | bigint | No | | | |
| Sha256 | nvarchar(64) | No | | | shows that the file has not changed |
| PurgedAt | datetimeoffset(0) | Yes | | | the file was removed by a retention rule; the row stays |

Indexes: `UX_UploadedDocument_StorageKey`, `IX_UploadedDocument_DocumentCategoryId_ContentType`.
Check constraints: `CK_UploadedDocument_SizeBytes`: `> 0`.
Seed data: none.

The table that owns a document (application, approval record, import batch) refers to it, and that owner decides who
may open it.

## Relationships

The `CreatedBy` and `UpdatedBy` links to `UserAccount` are left out.

```mermaid
erDiagram
    UserAccount ||--o{ UserRole : holds
    Role ||--o{ UserRole : "given as"
    Department |o--o{ UserRole : scopes
    Role ||--o{ RolePermission : has
    Permission ||--o{ RolePermission : "granted by"
    UserAccount ||--o{ ActingAppointment : acts
    Role ||--o{ ActingAppointment : "acted as"
    Department |o--o{ ActingAppointment : scopes
    ApprovalRecord ||--o{ ActingAppointment : authorises
    UserAccount ||--o{ VerificationToken : receives

    ApprovalType ||--o{ ApprovalRecord : classifies
    ApprovingBody ||--o{ ApprovalRecord : decides
    Department |o--o{ ApprovalRecord : "decided in"
    UploadedDocument |o--o{ ApprovalRecord : "scan of"
    ApprovalRecord |o--o| ApprovalRecord : corrects

    UserAccount |o--o{ AuditEntry : did
    ActingAppointment |o--o{ AuditEntry : "acting for"
    AuditEntry ||--o{ AuditEntryChange : records
    UserAccount |o--o{ SecurityIncident : concerns

    Role ||--o{ ConfigurationParameter : owns
    ApprovingBody |o--o{ ConfigurationParameter : "authority for"
    ConfigurationParameter ||--o{ ConfigurationParameterValue : "has versions"
    Department |o--o{ ConfigurationParameterValue : overrides
    ApprovalRecord |o--o{ ConfigurationParameterValue : authorises
    ConfigurationParameterValue |o--o| ConfigurationParameterValue : replaces

    Notice ||--o{ NoticeVersion : "has versions"
    Department |o--o{ NoticeVersion : "addressed to"
    UserAccount |o--o{ NoticeVersion : decides
    NotificationEvent ||--o{ NotificationTemplate : "worded by"
    NotificationEvent ||--o{ Notification : triggers
    UserAccount ||--o{ Notification : receives
    Notification ||--o{ NotificationDelivery : "sent as"
    VerificationToken |o--o{ NotificationDelivery : "carried by"

    UploadedDocument ||--o{ ImportBatch : "source of"
    ImportBatch ||--o{ ImportError : reports
    ImportBatch |o--o{ BackgroundJob : "processed by"
    UploadedDocument |o--o{ BackgroundJob : "result of"
    ActingAppointment |o--o{ BackgroundJob : "asked for through"
    BackupRun ||--o{ RestoreRun : "restored by"
    DocumentCategory ||--o{ DocumentCategoryFileType : accepts
    DocumentCategoryFileType ||--o{ UploadedDocument : types
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-SEC-01 | UserAccount (hash, lock, security stamp), VerificationToken, the three `SEC.*` parameters. The password rules and common-password list are Facade code; the session timeout is in the cookie; the rate limit (NFR-SEC-05) is middleware |
| FR-SEC-02 | Role.RequiresMfa, VerificationToken with purpose SignIn |
| FR-SEC-03 | Role, UserRole, Permission, RolePermission, Department |
| FR-SEC-04 | UserAccount.Status, UserRole |
| FR-SEC-05 | ActingAppointment, AuditEntry.ActingAppointmentId, the two ActingAppointment events |
| FR-SEC-06, BR-43 | `CK_NoticeVersion_NotOwnApproval` here; `CreatedBy` on every table lets the Facade compare entry and approval; the examiner rules come with EXM1 |
| FR-SEC-07 | AuditEntry, AuditEntryChange, the append-only triggers |
| FR-SEC-08 | ConfigurationParameter, ConfigurationParameterValue |
| FR-SEC-09, BR-41 | ApprovalRecord, ApprovalType, ApprovingBody, UploadedDocument |
| FR-SEC-10 | Notice, NoticeVersion, Notification, NotificationDelivery |
| FR-SEC-11 | no table: the dashboards count rows of the other modules |
| FR-SEC-12 | Permission.IsExport, RolePermission, AuditEntry with action Exported |
| FR-SEC-13 | BackupRun, RestoreRun |
| FR-SEC-14 | ImportBatch, ImportError, BackgroundJob. The target rows come with ACA1, STU1, FIN1 and EXM1; the list of CGPA differences refers to students and comes with EXM1 |
| FR-SEC-15 | NotificationEvent, NotificationTemplate |
| FR-SEC-16 | no table here: archiving is a mark on the batch, designed with ACA1 |
| BR-42 | versions, corrections and end dates instead of deletes; only notifications, deliveries, verification tokens and jobs are deleted, after 1 year |
| Retention, Section 11.3; NFR-PRV-03 | IX_Notification_CreatedAt, IX_VerificationToken_CreatedAt, IX_BackgroundJob_Status_CreatedAt, UploadedDocument.PurgedAt, anonymising of UserAccount |
| Section 12.1 reports | none belongs to this module; the list screens use the indexes named above |

## Open points for the product owner

Approving SEC1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **`aca.Department` is created with SEC1**, not ACA1, because department-scoped roles need it. The codes CSE, BBA,
   CIVIL and ENG are proposals; they appear in approval references.
2. **Approval reference codes.** BR-41 gives the format DEPT-TYPE-YYYY-NNNN but no list of codes. Please check the
   body codes (SYN, AC, REG, ...) and type codes (ACT, CUR, READ, ...) above against the ones your offices use.
3. **Name and contact data.** The display name is kept on the account, although teachers, staff and students will
   also have a name in their profile. Proposed: keep it, because the System Administrator and new applicants have no
   profile; the profile screens update both together. Email and mobile are stored only on the account, and the
   profiles show them from there.
4. **When an applicant becomes a student**, proposed: the same account continues, gains the Student role, and its
   user name changes to the student ID. The other choice is a second account. Also, two applicants who share a mobile
   number cannot both use it as their user name; the second one registers with an email.
5. **Multi-factor sign-in** does not say which method. Proposed: a 6-digit code by email or SMS, using the same
   table as the other codes. An authenticator app would need one more column.
6. **`CreatedBy` may be empty**, although the design template says it may not. Background jobs, applicants who
   register themselves and the first administrator have no signed-in user.
7. **File limits.** SR-20 asks for size and type limits but gives none. Please check the proposed ones.
8. **Who may edit and approve notices** is not stated. The proposed roles are in the `sec.RolePermission` seed and
   can be changed later on screen.
9. **Issued documents** (number, QR token, status) are listed under WEB1, the last release, but grade sheets and
   transcripts need them in Release 3 (FR-EXM-25). Proposed: design that table with EXM1.
10. **Notices have no file attachment**, because no requirement asks for one. Say so if you want it.
11. **The audit log is protected by two database triggers.** EF Core cannot generate triggers, so their SQL is
    added by hand to the generated SEC1 migration. Approving SEC1 allows this one exception to the rule that
    migration files are not written by hand.
12. **Verification tokens are deleted after 1 year**, like notifications. Section 11.3 gives no period for them.
13. **Two exceptions to `docs/database/schema.md`.** AuditEntry, AuditEntryChange and ImportError have no audit
    columns, because they are written once. The `CreatedBy` and `UpdatedBy` foreign keys have no index, because it
    would slow every save and no screen needs it.
14. **Two requirement questions** are in `docs/questions.md` with proposed answers: Q-05 (may the System
    Administrator see marks in the audit log?) and Q-06 (do the session and lockout settings wait for the next
    semester?). Neither answer changes a table.

## SEC1a: approval scope and authorised roles (Approved)

- Status: Approved on 2026-12-21, built by the migration `SEC1a_ApprovalScopeAndRoles`
- Requirements covered: BR-41, BR-43, FR-SEC-03 to FR-SEC-06, FR-SEC-09, SR-04, with the product owner's
  answers Q-10 and Q-11 of 2026-12-20 in `../../questions.md`
- Depends on approved keys: SEC1
- Size: 2 new tables, 1 new column in each of 3 tables of SEC1, 1 new seed row and 5 changed ones. No column of SEC1 changes or disappears.

Why: Q-11 asks that a decision of a university-level body counts in a department only when its scope says so, and SEC1
has no column for that scope. Q-10 asks for an independent authorisation of permanent privileged roles, and
`sec.UserRole` cannot refer to one.

### Tables of SEC1a

#### sec.ApprovalRecord (one new column)

Purpose: says for whom the decision counts. Requirements: BR-41, FR-SEC-09, Q-11.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Scope | nvarchar(30) | Yes | | | University, SelectedDepartments, OwnDepartment. Null only in records made before SEC1a |

Indexes: none.
Check constraints: `CK_ApprovalRecord_Scope`: one of the values above or null; `CK_ApprovalRecord_ScopeDepartment`:
`Scope IS NULL`, or `Scope = 'OwnDepartment'` with `DepartmentId` set, or another scope with `DepartmentId` null.
Seed data: none.

- A departmental body (Department Chairman, Academic Committee, Examination Committee) always has `OwnDepartment`.
- For every other body the person who records the decision must choose the whole university or name the departments.
  Nothing is chosen in advance.
- A record with `Scope` null counts only in its `DepartmentId`. When that is null too, it authorises nothing new. It is
  put right by a correction (BR-41), which asks for the scope. What it authorised before stays valid.
- `SelectedDepartments` authorises an action of a named department, never one for the whole university.

#### sec.ApprovalRecordDepartment (new)

Purpose: the departments a decision of a university-level body names. Requirements: BR-41, FR-SEC-09, Q-11. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | a record with `Scope = SelectedDepartments` has one row or more; the Facade checks this, because it spans two tables |
| DepartmentId | int | No | FK | aca.Department.Id | |

Indexes: `UX_ApprovalRecordDepartment_ApprovalRecordId_DepartmentId` (unique),
`IX_ApprovalRecordDepartment_DepartmentId`.
Seed data: none.

The rows are saved with their record and never changed or deleted (BR-42). Only a record with
`Scope = SelectedDepartments` may have rows here; the Facade refuses them for any other scope.

#### sec.ApprovalRecordRole (new)

Purpose: the person, role and department that an order of the type ROLE or ACT (acting appointment) names, one row for
each. Requirements: BR-41, BR-43, FR-SEC-04, FR-SEC-05, Q-10. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | a record of the type ROLE or ACT has one row or more, a record of another type has none; the Facade checks both |
| UserAccountId | int | No | FK | sec.UserAccount.Id | who receives the role. The account is therefore created before the order is recorded |
| RoleId | int | No | FK | sec.Role.Id | a role with `NeedsAuthorization = 1` |
| DepartmentId | int | Yes | FK | aca.Department.Id | set when the role's scope is Department, otherwise null. The scope of the record must cover it |

Indexes: `UX_ApprovalRecordRole_ApprovalRecordId_UserAccountId_RoleId_DepartmentId` (unique; SQL Server treats two
nulls as equal here), `IX_ApprovalRecordRole_UserAccountId`, `IX_ApprovalRecordRole_RoleId`,
`IX_ApprovalRecordRole_DepartmentId`.
Seed data: none.

The text in `Subject` is for readers only: the system compares these rows with the role or the acting appointment that
is given. The rows are saved with their record and never changed or deleted (BR-42).

`sec.ActingAppointment` already refers to its order and needs no new column. The Facade checks that the order has a row
for the same person, office and department. An ACT record made before SEC1a has no rows: it stays valid for the
appointments it already authorised, and needs a correction before a new one.

#### sec.Role (one new column)

Purpose: marks the privileged roles. Requirements: FR-SEC-04, FR-SEC-06, Q-10.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| NeedsAuthorization | bit | No | | | default 0. 1: the role is given only with an approval record |

Seed data: 1 for Registrar, ControllerOfExaminations, Accountant, DepartmentChairman and SystemAdministrator.

#### sec.UserRole (one new column)

Purpose: the authorisation behind a privileged role. Requirements: FR-SEC-04, FR-SEC-06, BR-41, Q-10.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| ApprovalRecordRoleId | int | Yes | FK | sec.ApprovalRecordRole.Id | required by the Facade when the role has `NeedsAuthorization = 1`; its person, role and department must be those of this row. Null for other roles, for roles given before SEC1a and for the first administrator, who is made at start-up |

Indexes: `UX_UserRole_ApprovalRecordRoleId` (unique, where `ApprovalRecordRoleId IS NOT NULL AND RevokedAt IS NULL`):
one line of an order gives one role. When a used line is free again is open point 5; the Facade checks it.

When an order is corrected (BR-41), the Facade follows `SupersedesId`: a line that the earlier version had used counts as
used in the correction too. If the correction leaves out or changes a line whose role or acting appointment is still in
force or still to come, that role or appointment must be ended first. Otherwise the correction is refused, so that
nobody keeps a role that only a wrong order supports.

#### sec.ApprovalType (one new seed row)

Seed data: ROLE Role assignment.

### Relationships of SEC1a

```mermaid
erDiagram
    ApprovalRecord ||--o{ ApprovalRecordDepartment : "counts for"
    Department ||--o{ ApprovalRecordDepartment : "named in"
    ApprovalRecord ||--o{ ApprovalRecordRole : orders
    UserAccount ||--o{ ApprovalRecordRole : receives
    Role ||--o{ ApprovalRecordRole : "given by"
    Department |o--o{ ApprovalRecordRole : "role in"
    ApprovalRecordRole |o--o{ UserRole : authorises
```

### Open points of SEC1a for the product owner

Approving SEC1a accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Which roles are privileged?** Q-10 does not name them. Proposed: Registrar, Controller of Examinations,
   Accountant, Department Chairman and System Administrator, that is, the four offices of FR-SEC-05 and the
   administrator.
2. **What is an independent authorisation?** Proposed: a written order, recorded as an approval record of the type
   ROLE. The person who records it is neither the System Administrator who gives the role nor someone who receives a
   role by it (BR-43). A record without a known recorder does not count. One exception is needed on a new
   installation, where nobody else can record approvals yet: the administrator may record the order for the first
   Registrar. The exception ends for good once any account has been given the role Registrar, even if that role never
   started, has ended or was revoked.
3. **Roles with an end date and acting appointments.** Q-10 speaks of permanent assignments. Proposed: the order is
   needed for these roles with and without an end date, and the rule of point 2 on who records it also holds for the
   orders of acting appointments. Otherwise an end date far in the future would avoid the rule.
4. **Who may order a privileged role?** Q-11 asks the system to check the issuing authority, but the requirements do
   not say which body appoints whom. Proposed: the Syndicate for all five roles, and the Registrar also for the
   Accountant, the Department Chairman and the System Administrator. An order of another body is refused. The same
   question for acting appointments is Q-12 in `../../questions.md`.
5. **May one order give a role twice?** Proposed: no, except to put an entry mistake right. The line of the order is
   free again only when the role was revoked before its start date or on the day it was entered. Who loses the role
   later and is to receive it again needs a new order.

SEC1a does not settle Q-15 (an administrator who widens their own role in the permission matrix). If the answer is a
second administrator who confirms the change, that needs a further table change.


## SEC1b: authenticator app for the second sign-in step (Draft)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-SEC-02, FR-SEC-01, FR-SEC-03, FR-SEC-07, BR-42, BR-43, NFR-SEC-04, with the product owner's
  answer to Q-18 of 2026-12-22 and the proposed answers to Q-28 and Q-29 in `../../questions.md`
- Depends on approved keys: SEC1, SEC1a
- Size: 1 new table, 1 new column in `sec.Role` and 1 in `sec.Permission`, new seed rows (1 permission, 2 notification
  events and their templates) and changed seed values. No column of SEC1 or SEC1a changes or disappears.

Why: Q-18 says a code sent to the same mailbox or phone as the reset link is not enough for privileged accounts. It asks
for time-based codes from an authenticator app (TOTP), configurable by role and by effective privileges. Enrolling,
replacing and recovering an authenticator must be separate, authorised and audited procedures, and a password reset must
never remove or bypass it. SEC1 holds codes only as messages (`sec.VerificationToken`), so nothing can hold the secret of
an app.

How it works:

1. The System Administrator sees the person and their university ID card and gives a **permit** of a stated kind, with a
   reason. The site shows a one-time **enrollment code** once, which the administrator hands over in person. Nobody gets
   a permit for their own account.
2. The person signs in with the password, types the enrollment code and adds the shown key to a free authenticator app.
   The first right code from the app makes the authenticator **Active**; that code cannot be used again.
3. From then on the person gives the app's code after the password, instead of a message code, whenever they need the
   authenticator (below). Wrong codes count as failed sign-ins (FR-SEC-01) and also on a counter that a lock does not
   reset.
4. A lost or replaced phone: the administrator gives a new permit (Recovery or Replacement). In the same transaction this
   ends the old authenticator first and then adds the new row, which refers to the old one. A password reset changes
   nothing here.

**Who needs the authenticator.** A person needs it when any role they hold today, whether given (`sec.UserRole`), acting
(`sec.ActingAppointment`) or following from an assignment (for example the committee chairman of EXM1), has
`SecondStepMethod = Authenticator`, or allows a permission with `RequiresAuthenticator = 1`. Otherwise a role with
`RequiresMfa = 1` uses the message code of SEC1, and all other people have no second step.

### Tables of SEC1b

#### sec.UserAuthenticator (new)

Purpose: one authenticator app of one person, from the permit to its end. Requirements: FR-SEC-02, FR-SEC-07, BR-42,
BR-43, NFR-SEC-04, Q-18, Q-28. Audited: yes; `SecretCiphertext` and `EnrollmentCodeHash` are logged as "(not shown)",
and `LastUsedTimeStep` is not logged, because it changes at every sign-in.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UserAccountId | int | No | FK | sec.UserAccount.Id | whose authenticator |
| Status | nvarchar(30) | No | IX | | Permitted, Active, Ended. Denormalized: it follows from `ActivatedAt` and `EndedAt`, but the filtered unique index and the list filter need it; the check constraints keep them consistent |
| PermitKind | nvarchar(30) | No | | | FirstEnrollment, Replacement (the old phone still works), Recovery (it is lost or broken), Bootstrap (open point 3) |
| ReplacesId | int | Yes | FK | sec.UserAuthenticator.Id | the authenticator or permit this one replaces |
| PermittedBy | int | Yes | FK | sec.UserAccount.Id | the System Administrator who gave the permit; never the person themselves. Null only for a Bootstrap permit, which the server operator gives at start-up |
| PermittedAt | datetimeoffset(0) | No | | | |
| PermitReason | nvarchar(500) | No | | | for example "phone lost on 20 Dec 2026" |
| IdentityCheck | nvarchar(200) | Yes | | | what the administrator saw, for example "university ID card E-0412". Required with `PermittedBy` |
| EnrollmentCodeHash | nvarchar(200) | Yes | | | bcrypt hash of the one-time code (12 letters and digits) handed over in person, or set by the operator for Bootstrap; cleared when the authenticator becomes Active or ends |
| PermitExpiresAt | datetimeoffset(0) | No | IX | | end of the permit (open point 4) |
| SecretCiphertext | varbinary(64) | Yes | | | the 20-byte TOTP secret: key version (1 byte), nonce (12), encrypted secret (20), tag (16) = 49 bytes, AES-256-GCM with the associated data `sec.UserAuthenticator:{Id}:{UserAccountId}`, so a copied value does not work in another row (NFR-SEC-04). Set when enrollment starts, cleared when the authenticator ends |
| ActivatedAt | datetimeoffset(0) | Yes | | | the first right code |
| LastUsedTimeStep | bigint | Yes | | | the 30-second step of the last accepted code, set by the activating code too. A code of that step or an earlier one is refused (no replay) |
| FailedCodeCount | int | No | | | default 0: wrong app codes in a row, also across locks; set to 0 by a right code. At the limit of open point 7 the authenticator ends |
| EndedAt | datetimeoffset(0) | Yes | | | |
| EndedBy | int | Yes | FK | sec.UserAccount.Id | the administrator who ended it, also by giving a new permit; null when a permit expired or the code limit ended it |
| EndReason | nvarchar(500) | Yes | | | |
| CreatedAt | datetimeoffset(0) | No | | | audit |
| CreatedBy | int | Yes | FK | sec.UserAccount.Id | audit; null only for a Bootstrap permit made at start-up (SEC1 open point 6) |
| UpdatedAt | datetimeoffset(0) | Yes | | | audit |
| UpdatedBy | int | Yes | FK | sec.UserAccount.Id | audit |
| RowVersion | rowversion | No | | | concurrency |

Indexes: `UX_UserAuthenticator_UserAccountId_Open` (unique, where `Status IN ('Permitted','Active')`): at most one open
authenticator or permit per person; `UX_UserAuthenticator_ReplacesId` (unique, where not null); `IX_UserAuthenticator_UserAccountId`;
`IX_UserAuthenticator_Status`; `IX_UserAuthenticator_PermitExpiresAt` (where `Status = 'Permitted'`, for the clean-up);
`IX_UserAuthenticator_PermittedBy` (where not null); `IX_UserAuthenticator_EndedBy` (where not null).
Check constraints:

- `CK_UserAuthenticator_Status`: the three values above. `CK_UserAuthenticator_PermitKind`: the four values above.
- `CK_UserAuthenticator_PermittedBy`: `(PermitKind = 'Bootstrap' AND PermittedBy IS NULL) OR (PermitKind <> 'Bootstrap'
  AND PermittedBy IS NOT NULL AND IdentityCheck IS NOT NULL)`.
- `CK_UserAuthenticator_NotSelf`: `PermittedBy IS NULL OR PermittedBy <> UserAccountId` (BR-43, Q-28).
- `CK_UserAuthenticator_Permitted`: `Status <> 'Permitted' OR (EnrollmentCodeHash IS NOT NULL AND ActivatedAt IS NULL
  AND EndedAt IS NULL)`.
- `CK_UserAuthenticator_Active`: `Status <> 'Active' OR (SecretCiphertext IS NOT NULL AND ActivatedAt IS NOT NULL AND
  LastUsedTimeStep IS NOT NULL AND EnrollmentCodeHash IS NULL AND EndedAt IS NULL)`.
- `CK_UserAuthenticator_Ended`: `Status <> 'Ended' OR (EndedAt IS NOT NULL AND EndReason IS NOT NULL AND
  SecretCiphertext IS NULL AND EnrollmentCodeHash IS NULL)`.
- `CK_UserAuthenticator_NotEnded`: `Status = 'Ended' OR (EndedAt IS NULL AND EndedBy IS NULL AND EndReason IS NULL)`.
- `CK_UserAuthenticator_Dates`: `PermitExpiresAt > PermittedAt AND (ActivatedAt IS NULL OR ActivatedAt >= PermittedAt)
  AND (EndedAt IS NULL OR EndedAt >= PermittedAt)`.
- `CK_UserAuthenticator_FailedCodeCount`: `>= 0`.

Seed data: none.

- Rows are never deleted (BR-42): an ended authenticator stays as history without its secret or code.
- A code is accepted by one conditional update, and only when it changes one row, so two sign-ins at the same moment
  cannot both use it: `UPDATE ... SET LastUsedTimeStep = @step, FailedCodeCount = 0 WHERE Id = @id AND Status = 'Active'
  AND (LastUsedTimeStep IS NULL OR LastUsedTimeStep < @step)`.
- An expired permit is ended (EndReason "permit expired", code and secret cleared) by the hourly job of SEC1 and at any
  sign-in or enrollment attempt of that person, so its code and secret do not stay.
- A new permit for someone with an open row ends that row first (with `EndedBy`) and then adds the new one with
  `ReplacesId`, both in one transaction (SR-12). The ending is saved before the insert, because EF Core does not know the
  filter of the unique index.
- Activating or ending an authenticator changes `sec.UserAccount.SecurityStamp`, so open sessions end. The person gets
  the events below by email, so a change made by someone else is noticed.
- Reaching the limit of wrong codes ends the authenticator, records a `sec.SecurityIncident` and sends
  `SEC.SecurityAlert` to the System Administrators. The person then needs a Recovery permit.

#### sec.Role (one new column)

Purpose: the method of the second step per role. Requirements: FR-SEC-02, Q-18.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| SecondStepMethod | nvarchar(30) | No | | | MessageCode (the code by email or SMS of SEC1) or Authenticator; default MessageCode. Used only when `RequiresMfa = 1` |

Check constraints: `CK_Role_SecondStepMethod`: the two values above.
Seed data: Authenticator for the five roles with `RequiresMfa = 1` (ExaminationCommitteeChairman,
ControllerOfExaminations, Registrar, Accountant, SystemAdministrator); MessageCode for all others.

#### sec.Permission (one new column)

Purpose: the effective privileges that need the authenticator, whatever role gives them. Requirements: FR-SEC-02,
FR-SEC-03, Q-18.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| RequiresAuthenticator | bit | No | | | default 0. 1: whoever holds a role that allows this permission needs the authenticator |

Seed data: 1 for the permissions that can take over accounts or access: `SEC.User.Manage`, `SEC.Permission.Manage`,
`SEC.ActingAppointment.Manage` and `SEC.Authenticator.Manage`. 0 for all others; each later key says which of its
permissions need it (for example marks, results and payments). Whether the Department Chairman and the holders of
`SEC.Parameter.Manage` or `SEC.Notice.Approve` need it too is Q-29.

#### sec.Permission and sec.RolePermission (new seed rows)

Seed data: `SEC.Authenticator.Manage` ("Give authenticator permits and end authenticators"), allowed for
SystemAdministrator only, with `RequiresAuthenticator = 1`. Like `SEC.User.Manage` it cannot be given to another role
(Q-10), because a permit lets its holder take over an account.

#### sec.NotificationEvent and sec.NotificationTemplate (new seed rows)

Seed data: `SEC.AuthenticatorActivated` and `SEC.AuthenticatorEnded`, each with an in-app and an email template
(enabled) and an SMS template (disabled until a provider is chosen, Q-02). The text says what changed, when, and to call
the System Administrator if the person did not ask for it. It holds no code and no key.

### Relationships of SEC1b

```mermaid
erDiagram
    UserAccount ||--o{ UserAuthenticator : "signs in with"
    UserAccount |o--o{ UserAuthenticator : "permits (PermittedBy)"
    UserAccount |o--o{ UserAuthenticator : "ends (EndedBy)"
    UserAuthenticator |o--o| UserAuthenticator : "replaces"
```

### Open points of SEC1b for the product owner

Approving SEC1b accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Who gives a permit, and how is the person identified?** This is Q-28. Proposed: the System Administrator, after
   seeing the person and their university ID card, with a reason; never for their own account. Another System
   Administrator gives the permit of a System Administrator.
2. **Every enrollment needs a permit**, also the first one, because Q-18 asks that enrolling is authorised. Otherwise
   whoever controls the mailbox could enroll their own phone at the first sign-in.
3. **When no other System Administrator exists**, nobody can give a System Administrator a permit, neither on a new
   installation nor after the only administrator lost their phone. Proposed: the server operator sets an enrollment code
   in the environment variable `FirstAdministrator__AuthenticatorCode` and restarts the site, as for the first
   administrator. The site then records a Bootstrap permit for that administrator, valid for the time of point 4, and the
   operator removes the variable. This works only while no other active System Administrator exists; otherwise the site
   ignores the variable and says so in its log. The mailbox alone is never enough.
4. **How long a permit lasts.** Section 13 has no value. Proposed: 24 hours. Wrong enrollment codes count as failed
   sign-ins, so the account locks after 5 (FR-SEC-01).
5. **Until everyone has enrolled.** Proposed: a person who needs the authenticator but has never had an Active one still
   signs in with the message code while the deployment setting `SignIn:AllowCodeUntilEnrolled` is on. Someone whose
   authenticator ended never falls back to the message code. The setting is on in development; in production the site
   does not start with it on (Q-18: required before production). When it is off, such a person signs in only through a
   permit.
6. **Who may change the method of a role or the flag of a permission?** Q-18 asks for configurable methods, but choosing
   the message code again also weakens the sign-in of the System Administrator, which is the question of Q-15. Proposed:
   until Q-15 is answered, both change only through a new migration, not on a page.
7. **The limit of wrong app codes.** Section 13 has none. The lock of FR-SEC-01 alone allows about 480 guesses a day.
   Proposed: after 20 wrong codes in a row, across locks, the authenticator ends and the administrators are alerted.
8. **The codes follow the common standard** (RFC 6238: HMAC-SHA1, 6 digits, a new code every 30 seconds, one step of
   clock difference allowed), so every free authenticator app works. These are not Section 13 parameters. .NET computes
   them without a package. A QR code to scan needs a library and its own ADR; until then the site shows the key as text
   to type into the app.
9. **No recovery codes.** Q-18 asks for a separate, authorised recovery, so a lost phone always goes through a Recovery
   permit (point 1, or point 3 for the only administrator), never through codes the person keeps.
10. **The key `Authenticator__Key`** (32 random bytes in Base64) is set like `FileStore__Key`; `Authenticator__KeyVersion`
    names it. Outside development the site does not start without it while anyone needs the authenticator. To change
    the key, the operator adds the new key with the next version; each secret is decrypted with the key of its version
    and saved again with the new one at its next use. If a key is lost, every authenticator encrypted with it needs a
    Recovery permit. Keep the keys apart from the backups.


## SEC1c: who may order which appointment (Approved)

- Status: Approved on 2026-12-27, built by the migration `SEC1c_AppointingAuthorities`
- Requirements covered: FR-SEC-04, FR-SEC-05, FR-SEC-03, FR-SEC-07, FR-SEC-09, BR-41, BR-42, BR-43, with the product owner's
  answers to Q-12 (2026-12-20), Q-19 to Q-22 (2026-12-22) and Q-23 (2026-12-26) in `../../questions.md`
- Depends on approved keys: SEC1, SEC1a. Not on SEC1b: whichever of the two is built second sets
  `RequiresAuthenticator = 1` on the new permission
- Size: 2 new tables, 1 new column in `sec.ApprovingBody`, new seed rows (1 approval type, 1 permission and its matrix
  row, 14 list entries) and 4 changed ones. No column of SEC1, SEC1a or SEC1b changes or disappears.

Why: Q-12 asks that the issuing authority of every acting appointment order is checked against a configurable list per
office, and that no authority is hard-coded. Q-19 to Q-22 answered who is on the list at the start, who approves it, who
keeps it and how a change is approved, and Q-23 that the same list holds the permanent privileged roles. Today the body of an
ACT order is not checked at all, that of a ROLE order is checked against a list fixed in the code (SEC1a, open point 4), and
no table can hold the list.

How it works:

1. **The list.** Each entry says: this body or office (`sec.ApprovingBody`) may order this kind of appointment
   (acting or permanent) for this role; an entry for one kind never allows the other (Q-23). Acting means an order of the
   type ACT, Permanent an order of the type ROLE, also when the role gets an end date. The body of an order needs an entry of
   that kind **in force** for the role twice: when the order is recorded, for each of its lines (`sec.ApprovalRecordRole`,
   SEC1a), and again when the role or the acting appointment is entered from it. Otherwise it is refused, naming the bodies
   that may order it. So a change of the list counts for every new appointment, and those recorded earlier stay as they are
   and are never checked again (Q-23, BR-42). In a correction of an order by the same body (BR-41), a line that an earlier
   version of the order already used (same person, role and department) is not checked again, so that the order behind a
   running appointment can always be corrected; new and changed lines are checked.
2. **The first entries** are seeded in force. Acting (Q-19): the Syndicate for all four offices of FR-SEC-05; the Registrar
   also for the Accountant and the Department Chairman, never for an acting Registrar. Permanent (Q-23, as approved with
   SEC1a): the Syndicate for all five privileged roles; the Registrar also for the Accountant, the Department Chairman and
   the System Administrator. The list fixed in `RoleOrder` goes.
3. **A change** (a new entry, or the end of one) is entered by a System Administrator (Q-21) with the approval record of
   the Syndicate that decides it (Q-20, new type AUTH, current at entry and at confirmation) and a reason. It counts only
   after **a second System Administrator** confirms it (Q-22); until then the list is unchanged. The second one may also
   reject it with a reason, and the first one may withdraw it while it waits.
4. **Conflict of interest** (Q-22, BR-43): the person who enters and the person who confirms are not the same, the one
   who confirms did not record the AUTH record either (a record without a known recorder is refused), and neither may gain by
   the change. Both compare the change with the paper, because the record does not name the entry. Neither may hold, today or
   from a later start date, as a given or acting role, the office that the entry gives the power to order (the role in
   `sec.ApprovingBody.OfficeRoleId`, for example the Registrar for an entry of the body REG), nor the role the entry is
   for. Every change and decision is written to the audit log (FR-SEC-07).
5. **No office orders its own holder**, acting (Q-19: "never for an acting Registrar") or permanent (the Registrar is not
   among the bodies for that role in SEC1a): the Facade refuses an entry whose role is the `OfficeRoleId` of its body, so no
   list change can undo that answer.

### Tables of SEC1c

#### sec.AppointingAuthority (new)

Purpose: one entry of the list: a body or office may order one kind of appointment for one role. Requirements:
FR-SEC-04, FR-SEC-05, BR-41, Q-12, Q-19, Q-23. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AppointmentKind | nvarchar(30) | No | | | Acting (an order of the type ACT, FR-SEC-05) or Permanent (type ROLE, SEC1a) |
| RoleId | int | No | FK | sec.Role.Id | Acting: a role with `CanBeActing = 1`; Permanent: a role with `NeedsAuthorization = 1`. The Facade checks it |
| ApprovingBodyId | int | No | FK | sec.ApprovingBody.Id | the body or office that may give the order |
| Status | nvarchar(30) | No | | | Proposed (its addition waits for confirmation), InForce, NotAdopted (the addition was rejected or withdrawn), Ended. Denormalized: the change rows say the same, but the filtered unique index and the in-force check need it |
| InForceFrom | datetimeoffset(0) | Yes | | | the `DecidedAt` of the confirmed Add; the seed date for the seed rows. Denormalized, as `Status` |
| EndedAt | datetimeoffset(0) | Yes | | | the `DecidedAt` of the confirmed End. Denormalized, as `Status` |

Indexes: `UX_AppointingAuthority_AppointmentKind_RoleId_ApprovingBodyId` (unique, where `Status IN ('Proposed',
'InForce')`): one live entry per body, role and kind; `IX_AppointingAuthority_RoleId`,
`IX_AppointingAuthority_ApprovingBodyId`.
Check constraints: `CK_AppointingAuthority_AppointmentKind`: `IN ('Acting', 'Permanent')`;
`CK_AppointingAuthority_Status`: the values above;
`CK_AppointingAuthority_Dates`: `InForceFrom` is set for InForce and Ended and null otherwise; `EndedAt` is set exactly
for Ended, and not before `InForceFrom`.
Seed data (status InForce; 14 rows, one per kind, role and body):

| Kind | Role | Bodies | From |
|---|---|---|---|
| Acting | Registrar | SYN | Q-19 |
| Acting | ControllerOfExaminations | SYN | Q-19 |
| Acting | Accountant | SYN, REG | Q-19 |
| Acting | DepartmentChairman | SYN, REG | Q-19 |
| Permanent | Registrar | SYN | SEC1a, Q-23 |
| Permanent | ControllerOfExaminations | SYN | SEC1a, Q-23 |
| Permanent | Accountant | SYN, REG | SEC1a, Q-23 |
| Permanent | DepartmentChairman | SYN, REG | SEC1a, Q-23 |
| Permanent | SystemAdministrator | SYN, REG | SEC1a, Q-23 |

An entry covers every department: the department of an order is checked by the scope of the record (SEC1a, Q-11).
An entry is never deleted and never changes its body, role or kind; a different entry is a new row.

#### sec.AppointingAuthorityChange (new)

Purpose: one proposed change to the list, with its Syndicate decision and the second person's confirmation.
Requirements: FR-SEC-05, FR-SEC-07, BR-41, BR-43, Q-20, Q-21, Q-22. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AppointingAuthorityId | int | No | FK | sec.AppointingAuthority.Id | for an addition, the new entry with status Proposed |
| ChangeType | nvarchar(30) | No | | | Add, End |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | the Syndicate's decision (Q-20): body SYN, type AUTH, scope University. The Facade checks all three |
| Reason | nvarchar(500) | No | | | |
| RequestedById | int | No | FK | sec.UserAccount.Id | the System Administrator who entered it (Q-21). Denormalized: repeats `CreatedBy`, which may be null, while the check on the confirmation needs a requester |
| RequestedAt | datetimeoffset(0) | No | | | Denormalized, as `RequestedById` |
| Status | nvarchar(30) | No | | | Pending, Confirmed, Rejected, Withdrawn |
| DecidedById | int | Yes | FK | sec.UserAccount.Id | the second System Administrator who confirmed or rejected it, or the requester who withdrew it |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionNote | nvarchar(500) | Yes | | | required for Rejected |

Indexes: `UX_AppointingAuthorityChange_AppointingAuthorityId_Pending` (unique on AppointingAuthorityId, where
`Status = 'Pending'`): one waiting change per entry; `UX_AppointingAuthorityChange_AppointingAuthorityId_Add` (unique on
AppointingAuthorityId, where `ChangeType = 'Add'`): an entry is added once, and a seed entry never;
`UX_AppointingAuthorityChange_AppointingAuthorityId_End` (unique on AppointingAuthorityId, where
`ChangeType = 'End' AND Status = 'Confirmed'`): an entry ends once; `IX_AppointingAuthorityChange_AppointingAuthorityId`
(the history of an entry); `IX_AppointingAuthorityChange_Status_RequestedAt` (the list of waiting changes),
`IX_AppointingAuthorityChange_ApprovalRecordId`, `IX_AppointingAuthorityChange_RequestedById`,
`IX_AppointingAuthorityChange_DecidedById`.
Check constraints: `CK_AppointingAuthorityChange_ChangeType`, `CK_AppointingAuthorityChange_Status`: the values above;
`CK_AppointingAuthorityChange_Decision`: `DecidedById` and `DecidedAt` are both null exactly for Pending, and
`DecidedAt >= RequestedAt`;
`CK_AppointingAuthorityChange_NotOwnConfirmation`: for Confirmed and Rejected, `DecidedById <> RequestedById`; for
Withdrawn, `DecidedById = RequestedById` (BR-43); `CK_AppointingAuthorityChange_RejectNote`: `DecisionNote` is set for
Rejected and null for Pending.
Seed data: none. The seed entries came from the product owner's answers to Q-19 and Q-23, not from a Syndicate record.

A change is saved with its entry in one transaction (SR-12): Add makes the entry Proposed; confirming it makes the entry
InForce, rejecting or withdrawing it makes it NotAdopted. End leaves the entry InForce until it is confirmed, which makes
it Ended. Rows are never deleted (BR-42). The rules that span both tables are kept by the Facade, and the tests of SEC1c
prove each one:

- An Add is entered only together with its new Proposed entry; an End only for an InForce entry.
- Proposed means one pending Add; NotAdopted means its Add was rejected or withdrawn; Ended means one confirmed End.
- An InForce entry that is not a seed row has a confirmed Add, and its `InForceFrom` is that Add's `DecidedAt`.
- The conflict-of-interest rule of point 4 is checked when the change is entered and again when it is confirmed.

#### sec.ApprovingBody (one new column)

Purpose: the office that a body stands for, so that the conflict-of-interest rule and point 5 need no fixed list.
Requirements: BR-43, Q-12, Q-19, Q-22.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| OfficeRoleId | int | Yes | FK | sec.Role.Id | the role whose holder decides for this body; null for a council or committee |

Indexes: `IX_ApprovingBody_OfficeRoleId`.
Seed data (changed rows): REG Registrar; COE ControllerOfExaminations; ACC Accountant; CHR DepartmentChairman. SYN, AC,
ADC, UMC, ACOM and EXC stay null.

#### sec.ApprovalType, sec.Permission and sec.RolePermission (new seed rows)

Seed data:

- Approval type `AUTH` "Appointing authority": the Syndicate's decision on the list (Q-20).
- Permission `SEC.AppointingAuthority.Manage` ("Propose, confirm and withdraw changes to who may order appointments"),
  allowed for SystemAdministrator only, with `RequiresAuthenticator = 1` set by whichever of SEC1b and SEC1c is built
  second. Like
  `SEC.ActingAppointment.Manage` it cannot be given to another role (Q-10). Everyone with `SEC.User.View` sees the list.

### Relationships of SEC1c

```mermaid
erDiagram
    Role ||--o{ AppointingAuthority : "may be ordered for"
    ApprovingBody ||--o{ AppointingAuthority : "may order"
    AppointingAuthority ||--o{ AppointingAuthorityChange : "changed by"
    ApprovalRecord ||--o{ AppointingAuthorityChange : decides
    UserAccount ||--o{ AppointingAuthorityChange : "requests (RequestedBy)"
    UserAccount |o--o{ AppointingAuthorityChange : "confirms (DecidedBy)"
    Role |o--o{ ApprovingBody : "office of"
```

### Open points of SEC1c for the product owner

Approving SEC1c accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **The entries for the System Administrator** (kind Permanent). Everyone who keeps the list is a System Administrator, so by
   the conflict-of-interest rule (point 4) nobody can enter or confirm a change for that role. Proposed: these two entries
   change only through a new schema key that you approve. The other choice is that the Registrar enters or confirms a
   change for this role, which would widen your answer to Q-21. Either way it is an exception to Q-23, by which every
   later change follows Q-20 to Q-22; it also holds for adding a third body for this role.
2. **Who confirms** (Q-22 says "a second person"). Proposed: another System Administrator, because only that role keeps
   the list (Q-21). With only one System Administrator, no change can be confirmed and the list stays as it is.
3. **Bodies of a department** (Academic Committee, Examination Committee) may be put on the list later, but then they order
   only for their own department, by the scope of SEC1a. Q-19 gives them no entry.
4. **An order recorded earlier but not used yet.** By "How it works", point 1, it gives no new appointment once the entry of
   its body has ended; a body on the list must order it again. This follows your answer to Q-23, that a change counts for
   new appointments.
5. **Orders recorded before SEC1c.** The body of an ACT order was not checked until now. The same rule holds: appointments
   already made from such an order stay valid (BR-42), a new one needs a body that is on the list.
6. **The first list has no Syndicate decision.** Q-20 asks the Syndicate to approve the list and every change; the seed
   entries rest on your answers to Q-19 and Q-23. Proposed: your answer is the authority for the first list. If the Syndicate
   later confirms the list on paper, the record is kept as an approval record of the type AUTH, with no change rows.
7. **A corrected AUTH record.** When the Syndicate's decision is corrected (BR-41) after a change was confirmed, the
   confirmed change stays; if the correction undoes it, an End or a new Add is entered with the corrected record.
   Proposed: a correction of a record that a pending change uses makes that change wait until it is withdrawn and entered
   again with the current record.
8. **The last entry for an office.** Proposed: the Facade refuses to end the last InForce entry of a role, for each
   kind, so that somebody can always order its holder. The Syndicate's entries are expected to stay. This is checked when the End
   is entered and again when it is confirmed.
9. **No office orders its own holder** ("How it works", point 5). Q-19 says this only for an acting Registrar. Proposed: it
   holds for every office and for both kinds.

## SEC1d: taking over or discarding a notice draft (Draft)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-SEC-10, FR-WEB-07, FR-SEC-03, FR-SEC-06, FR-SEC-07, BR-42, BR-43, SR-04, SR-12, with the product
  owner's answer to Q-14 (2026-12-20) in `../../questions.md`
- Depends on approved keys: SEC1. Not on SEC1a, SEC1b or SEC1c
- Size: no new table, 5 new columns in `sec.NoticeVersion`, 2 new status values, 2 changed and 3 new check constraints, new
  seed rows (1 permission and its matrix rows). No column disappears.

Why: only its author can go on with a draft, so that nobody approves a text they helped to write. If the author leaves, the
draft blocks every later version, and the notice can only be withdrawn. Q-14 allows an authorised role to reassign or discard
such a draft, with a reason, without losing the draft, its authorship or its history, and without touching the published version.

How it works:

1. **Who.** A person whose role has the new permission `SEC.Notice.ManageDrafts` and covers the readers of the draft and of the
   published version of the same notice, as for every other action on a notice (SR-04). The requirements do not name these roles:
   Q-42. Proposed: those who may approve a notice.
2. **Reassign.** The draft gets the status Reassigned and is never changed again: it is the preserved original. In the same
   transaction a new version of the notice is made as a Draft with the same text, readers and last day. Its `AuthorId` is the
   new writer, and its `ContinuesId` points to the original. The writer has an active account and `SEC.Notice.Edit` for the
   same readers. A draft can be reassigned again; each writer then has their own version in the chain.
3. **Discard.** The draft gets the status Discarded. The notice is not withdrawn, the published version stays as it is, and any
   editor may write the next version. The form then starts from the published version, or empty when there is none, never from
   the discarded text. A Discarded version no longer counts for anything else either: who may act on the notice (SR-04) and
   which line the list shows follow from the newest version that is not Discarded, and from the published one. When every version is
   Discarded, the readers of the newest one count, so that a check always exists.
4. **Who may not approve** (BR-43). Everyone who wrote a part of the text: the `AuthorId` of the version and of every version
   before it in the `ContinuesId` chain. A version written after a rejection starts from the rejected text, so it continues that
   version and the chain goes on. The person who only reassigned the draft wrote nothing and may approve it, unless they
   gave it to themselves.
5. **Only a draft.** A version that waits for approval is approved or rejected, not reassigned or discarded.

### Tables of SEC1d

#### sec.NoticeVersion (five new columns, two new status values)

Purpose: who writes a version, which text it goes on with, and who closed a draft and why. Requirements: FR-SEC-10,
FR-WEB-07, BR-42, BR-43, Q-14. Audited: yes, as before.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| AuthorId | int | No | FK | sec.UserAccount.Id | the person who writes this version and the only one who may change it while it is a Draft. Until now this was `CreatedBy`, but the person who reassigns a draft creates the row for somebody else. The migration fills it from `CreatedBy` |
| ContinuesId | int | Yes | FK | sec.NoticeVersion.Id | the Reassigned or Rejected version of the same notice whose text this one took over |
| ClosedById | int | Yes | FK | sec.UserAccount.Id | who reassigned or discarded the draft |
| ClosedAt | datetimeoffset(0) | Yes | | | |
| ClosingReason | nvarchar(500) | Yes | | | the documented reason (Q-14) |

Status: Draft, PendingApproval, Published, Rejected, Replaced, and new **Reassigned** and **Discarded**.

Indexes: `UX_NoticeVersion_ContinuesId` (unique, where not null): a text is taken over once; `IX_NoticeVersion_AuthorId`;
`IX_NoticeVersion_ClosedById`.
Check constraints: `CK_NoticeVersion_Status`: the seven values above; `CK_NoticeVersion_NotOwnApproval` (changed):
`DecidedBy IS NULL OR DecidedBy <> AuthorId`, no longer `CreatedBy` (BR-43); `CK_NoticeVersion_Closed`: `ClosedById`, `ClosedAt`
and `ClosingReason` are all set for Reassigned and Discarded, and all null for every other status;
`CK_NoticeVersion_ClosedDraft`: a Reassigned or Discarded version has no `DecidedBy` and no `PublishedAt`;
`CK_NoticeVersion_Continues`: `ContinuesId IS NULL OR ContinuesId <> Id`.
Seed data: none.

Migration of the existing rows, in this order: add `AuthorId` as nullable; fill it from `CreatedBy`, and `ContinuesId` of each version
whose previous version is Rejected; make `AuthorId` NOT NULL; then add the foreign keys and replace the two changed check constraints. Every
version so far was saved by a signed-in person. If a row without `CreatedBy` exists after all, the migration stops with a message that
names it, because an author cannot be guessed.

The rules that span two rows are kept by the Facade, and the tests of SEC1d prove each one:

- Reassigned means that exactly one later version of the same notice has its `Id` as `ContinuesId`. A Rejected version is continued
  by the next one that is written. No other version is continued.
- A notice has at most one version that is Draft or PendingApproval, and it is the newest one.
- The approver is none of the authors in the chain (point 4). The check constraint covers only the last one.
- The person who closes a draft holds the permission for the readers of the draft and of the published version, or is the author who
  discards their own draft (open point 3). `RowVersion`
  finds the author who saves the same draft at that moment (SR-12).

The audit log names the text of a notice but does not keep it (SEC1), so the original text must stay in its own row.

#### sec.Permission and sec.RolePermission (new seed rows)

Seed data: `SEC.Notice.ManageDrafts` ("Reassign or discard the notice drafts of others"), allowed for Registrar,
ControllerOfExaminations and DepartmentChairman, the same roles as `SEC.Notice.Approve` (Q-42).

### Relationships of SEC1d

```mermaid
erDiagram
    Notice ||--|{ NoticeVersion : has
    UserAccount ||--o{ NoticeVersion : "writes (Author)"
    UserAccount |o--o{ NoticeVersion : "closes (ClosedBy)"
    UserAccount |o--o{ NoticeVersion : "decides (DecidedBy)"
    NoticeVersion |o--o| NoticeVersion : "continues"
```

### Coverage of SEC1d

| Asked by Q-14 | Served by |
|---|---|
| Reassign or discard by an authorised role in its jurisdiction | `SEC.Notice.ManageDrafts` with the scope check of point 1 |
| A documented reason for both | ClosingReason, `CK_NoticeVersion_Closed` |
| The original draft, authorship, contribution history and audit trail are kept | the Reassigned or Discarded row, AuthorId, the ContinuesId chain; the table is audited |
| A distinct status Discarded | Status |
| Discarding does not withdraw the notice or touch the published version | the status is that of one version; `Notice.WithdrawnAt` and the other versions do not change |
| Nobody who contributed approves | point 4, `CK_NoticeVersion_NotOwnApproval` |

### Open points of SEC1d for the product owner

Approving SEC1d accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Which roles** (Q-42). Proposed: Registrar and Controller for every notice, the Department Chairman for the notices of the
   own department. It is a cell of the permission matrix, so it can be changed later without a new table.
2. **When is a draft abandoned?** (Q-43) Proposed: the authorised person decides, and the reason is recorded. There is no
   waiting time, because the requirements name none.
3. **The author's own draft.** Proposed: the author may discard their own draft with a reason, without the new permission. Today
   they can only leave it or publish it.
4. **A new status Reassigned.** Q-14 names only Discarded. The original needs a status too, because it is no longer a draft that
   anyone can change.
5. **A new version after a rejection.** The next writer starts from the rejected text, which may be somebody else's. Today the
   author of that text may approve the new version. Q-14 speaks only of reassigned drafts. Proposed: the same rule here, so nobody
   who wrote a part of the text approves it. A department with only one person who may approve then needs the Registrar when that
   person wrote the rejected version.

## SEC1e: approved and versioned changes of the permission matrix (Draft)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-SEC-03, FR-SEC-06, FR-SEC-07, BR-42, BR-43, SR-12, with the product owner's answer to Q-15
  (2026-12-20) in `../../questions.md`
- Depends on approved keys: SEC1. Not on SEC1a to SEC1d: whichever of SEC1b and SEC1e is built second sets
  `RequiresAuthenticator = 1` on the new permission
- Size: 2 new tables, new seed rows (1 permission and its matrix rows), 1 data step on existing cells (open point 7). No table of SEC1
  changes.

Why: Q-15 forbids a System Administrator to widen their own access alone, also through a role. It asks for the approval of an
authority that does not benefit, for versions of the matrix, for a controlled way to give back what was removed by mistake, and
for a record of requester, approver, reason, old and new configuration and time. `sec.RolePermission` holds only the present
matrix and cannot hold a change that waits. Already built without a new table: nobody can allow a new action to a role they
hold, a reason is required, and the critical permissions cannot be removed. So today a permission that was taken from the role
System Administrator by mistake cannot be given back on the page at all; SEC1e adds the way.

How it works:

1. **The matrix in force** stays in `sec.RolePermission`, which every request reads. A change now goes through a request for one
   role (`sec.PermissionChange`) with the actions to allow or take away (`sec.PermissionChangeLine`) and a reason.
2. **Taking away needs no approval.** A change that only takes actions away widens nobody's access. It takes effect at once, as
   today, and is stored as Applied with its version number (Q-45).
3. **Allowing needs approval.** A change that allows any role a new action waits as Pending, and the matrix does not change
   meanwhile. This holds also for a role that the requester does not hold: a System Administrator makes accounts and gives them
   roles, so they could allow an action to such a role and then use it through a second account, which is the indirect way that
   Q-15 forbids. Today only the direct way is closed. The person who approves the change
   has the new permission `SEC.Permission.Approve`, is not the requester, and does not hold the role that gains, today or from a
   later day: given, acting or following from an assignment (FAC2, EXM1). So a second System Administrator can never approve a change for the role System Administrator (Q-15). The
   approver may reject it with a reason, and the requester may withdraw it while it waits. The requirements do not name the
   authority: Q-44. Proposed: the Registrar, and the Controller when the Registrar cannot decide.
4. **Versions.** Each applied change gets the next version number of its role. A line says what the action became; it was the
   opposite before, because a line is only written for an action that changes. The matrix of a role at an earlier version is the
   one in force with the lines of the later versions undone, without the permissions that came later (open point 6). So no copy of
   the whole matrix is stored.
5. **Giving back.** From the history of a role, "Give back" makes a new change that allows again what one earlier change took
   away, and points to it (`RestoresId`). By point 3 it waits for approval too (Q-45). Nothing is ever undone by deleting a row (BR-42).
6. **What can never be removed** (built already): from the System Administrator, managing accounts, permissions and
   acting appointments, seeing accounts, and seeing and making backups. `SEC.Authenticator.Manage` (SEC1b) and
   `SEC.AppointingAuthority.Manage` (SEC1c) join them when their keys are built, because only that role may hold them. SEC1e adds:
   `SEC.Permission.Approve` belongs only to the Registrar and the Controller, can never be given to another role, and is never
   taken from either of them. So a System Administrator can neither get it nor switch the approval off.

### Tables of SEC1e

#### sec.PermissionChange (new)

Purpose: one requested change of what a role may do, with its decision and version. Requirements: FR-SEC-03, FR-SEC-06,
FR-SEC-07, BR-43, Q-15. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| RoleId | int | No | FK | sec.Role.Id | the role whose actions change |
| VersionNo | int | Yes | | | the version of this role's matrix that the change made: 1, 2, 3 and so on; null until it is applied |
| Reason | nvarchar(500) | No | | | the justification |
| RestoresId | int | Yes | FK | sec.PermissionChange.Id | the applied change of the same role whose removals this one gives back |
| NeedsApproval | bit | No | | | 1 when a line allows an action. Denormalized: follows from the lines, but the check constraints on the decision need it |
| RequestedById | int | No | FK | sec.UserAccount.Id | Denormalized: repeats `CreatedBy`, which may be null, while the check on the decision needs a requester |
| RequestedAt | datetimeoffset(0) | No | | | Denormalized, as `RequestedById` |
| Status | nvarchar(30) | No | | | Pending, Applied, Rejected, Withdrawn |
| DecidedById | int | Yes | FK | sec.UserAccount.Id | the approver, or the requester who withdrew it; null when no approval was needed |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionNote | nvarchar(500) | Yes | | | required for Rejected |

Indexes: `UX_PermissionChange_RoleId_VersionNo` (unique, where `VersionNo IS NOT NULL`): also the history of a role;
`UX_PermissionChange_RoleId_Pending` (unique on RoleId, where `Status = 'Pending'`): one waiting change per role;
`IX_PermissionChange_RoleId_RequestedAt`; `IX_PermissionChange_Status_RequestedAt` (the list of waiting changes);
`IX_PermissionChange_RestoresId`; `IX_PermissionChange_RequestedById`; `IX_PermissionChange_DecidedById`.
Check constraints: `CK_PermissionChange_Status`: the values above; `CK_PermissionChange_VersionNo`: set and `>= 1` for Applied, null
for every other status; `CK_PermissionChange_NeedsApproval`: `NeedsApproval = 1 OR Status = 'Applied'`;
`CK_PermissionChange_Decision`: `DecidedById` and `DecidedAt` are both null for Pending and for a change with
`NeedsApproval = 0`, and otherwise both set with `DecidedAt >= RequestedAt`; `CK_PermissionChange_NotOwnDecision`: for Applied and
Rejected, `DecidedById IS NULL OR DecidedById <> RequestedById`; for Withdrawn, `DecidedById = RequestedById` (BR-43);
`CK_PermissionChange_RejectNote`: `DecisionNote` is set for Rejected, and null for Pending and for `NeedsApproval = 0`;
`CK_PermissionChange_Restores`: `RestoresId IS NULL OR RestoresId <> Id`.
Seed data: none.

A change took effect at `DecidedAt`, or at `RequestedAt` when no approval was needed.

#### sec.PermissionChangeLine (new)

Purpose: one action that a change allows or takes away. Requirements: FR-SEC-03, FR-SEC-07, Q-15. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| PermissionChangeId | int | No | FK | sec.PermissionChange.Id | |
| PermissionId | int | No | FK | sec.Permission.Id | |
| IsAllowed | bit | No | | | the new value; the old one was the opposite |

Indexes: `UX_PermissionChangeLine_PermissionChangeId_PermissionId` (unique), `IX_PermissionChangeLine_PermissionId`.
Check constraints: none.
Seed data: none.

A change and its lines are saved in one transaction, and so are its approval, its version number and the cells of
`sec.RolePermission` (SR-12). Neither table loses a row, and a line is never changed. The rules that span rows are kept by the
Facade, and the tests of SEC1e prove each one:

- A change has at least one line, and each line differs from the cell in force when it is requested and again when it is applied. If
  a cell changed meanwhile, the change can only be rejected or withdrawn.
- `sec.RolePermission` changes only through an applied change, the seed of an approved schema key, or the one data step of open
  point 7.
- `NeedsApproval` agrees with the lines.
- The approver did not make the request and does not hold the role that gains; both are checked when the change is decided. The cells
  that nobody may change (point 6 and NFR-SEC-06) are refused at the request and again when it is applied.
- `RestoresId` names an Applied change of the same role, and every line of the new change allows an action that the earlier one
  took away.
- Two changes for one role at the same moment cannot get the same version number: the unique index refuses the second one, and
  the page asks to open the role again.

#### sec.Permission and sec.RolePermission (new seed rows)

Seed data: `SEC.Permission.Approve` ("Approve new actions for a role in the permission matrix"),
allowed for Registrar and ControllerOfExaminations only (Q-44), with `RequiresAuthenticator = 1` set by whichever of SEC1b and
SEC1e is built second. Holders of `SEC.Permission.Manage` or `SEC.Permission.Approve` see the matrix and its history.

### Audit log of SEC1e

Both tables are logged like every audited table (FR-SEC-07): requester, approver, reason, the old and new value of each cell and the
time. The summary of the entries for `sec.RolePermission` is the reason.

### Relationships of SEC1e

```mermaid
erDiagram
    Role ||--o{ PermissionChange : "changed by"
    PermissionChange ||--|{ PermissionChangeLine : has
    Permission ||--o{ PermissionChangeLine : "allowed or taken away"
    PermissionChange |o--o{ PermissionChange : "gives back (Restores)"
    UserAccount ||--o{ PermissionChange : "requests (RequestedBy)"
    UserAccount |o--o{ PermissionChange : "decides (DecidedBy)"
```

### Coverage of SEC1e

| Asked by Q-15 | Served by |
|---|---|
| Nobody alone widens their own access, directly or through a role | point 3, `NeedsApproval`, `CK_PermissionChange_NeedsApproval`, `CK_PermissionChange_NotOwnDecision` |
| Approval by an authority that does not benefit; a second System Administrator is not enough | point 3, `SEC.Permission.Approve` (Q-44) |
| Versioned permission configurations | VersionNo with the lines (point 4) |
| A controlled way to give back permissions that were removed by mistake | RestoresId (point 5) |
| Critical authorisation and recovery capabilities cannot be removed | point 6, in the Facade |
| Requester, approver, justification, old and new configuration, time in the audit log | the two tables, both audited |

### Open points of SEC1e for the product owner

Approving SEC1e accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Who approves** (Q-44). Proposed: the Registrar, who by your answer to Q-23 already orders the permanent appointment of a System
   Administrator; the Controller when the Registrar asked for the change or would gain by it. No new role is made.
2. **Which changes need an approver** (Q-45). Proposed: every change that allows a role a new action. Taking an action away
   works at once, and the history says that no approval was needed. The other choice is that only changes to the requester's
   own roles need it, which leaves the way through a second account open.
3. **Giving back needs the same approval** (Q-45), also when the permission was removed only a minute ago. There is no shortcut that
   works without the Registrar or the Controller. The permissions of point 6 cannot be lost, so the system stays manageable.
4. **Who looks through the changes** (Q-46). NFR-SEC-06 names the readers of the audit log but no duty to review it. Proposed: the
   history of the matrix is open to the Registrar and the Controller at any time, and no periodic review is built.
5. **Changes made before SEC1e.** They are in the audit log but get no version number. The first change after it is version 1.
6. **New permissions of later modules** arrive with their schema key, whose list you approve. They are not versions of a role. For
   this reason a later key only adds rows for its own new permissions and never changes an existing cell. A
   permission belongs to an earlier version only when its `CreatedAt` is not later than that version. All permissions seeded before SEC1e
   carry the one fixed date of the seed and count from the start; from SEC1e on, a key seeds its permissions with the day of its migration.
7. **Cells that were switched off before they were protected.** Until 2026-12-27, managing acting appointments and seeing and making
   backups could be taken from the System Administrator. Proposed: the migration switches the cells of point 6 on again where they are
   off, and writes for each one an audit entry of the system (old value 0, new value 1, summary "SEC1e: protected permission
   restored"), because a migration does not pass through the audit interceptor. Where no cell is off, it changes nothing.
8. **The method of the second step per role** (SEC1b, open point 6) also weakens the sign-in when it is changed. Proposed: it still
   changes only through a migration, not through this approval.
