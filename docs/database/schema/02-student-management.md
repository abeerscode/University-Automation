# Schema: Student Management (STU1)

- Status: Approved on 2026-12-28; built by the migration `STU1_StudentRecords`
- Requirements covered: FR-STU-01 to FR-STU-06, FR-STU-16, FR-STU-17; the profile part of FR-STU-15; the student part of
  FR-SEC-14; BR-02, BR-03, BR-04, BR-41, BR-42, BR-44; Section 6 (status lifecycle); NFR-PRV-01, NFR-PRV-02
- Depends on approved keys: SEC1, SEC1a, ACA1
- Size: 7 tables
- Later key of this module: STU2 (readmission, suspension, withdrawal, clearance, document requests, graduation) gets its own
  section in this file

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as defined
  in `07-administration-security.md`. Every table below is audited, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`. No student and no row of a student is ever deleted.
- Every foreign key to a student is a `StudentId` `char(8)`. "The Facade" is the business layer: it checks what one row cannot
  show.
- **Email and phone** are the `Email` and `MobileNumber` of the student's account. SEC1 settled that they are stored only there.

## Tables: the student

### stu.Student

Purpose: one admitted student, of any status, with the personal data of Section 11.2. Requirements: FR-STU-01, FR-STU-02,
FR-STU-05, FR-STU-16, FR-STU-17, FR-SEC-14, BR-02, BR-04, NFR-PRV-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| StudentId | char(8) | No | PK | | admission year (2 digits), intake (1), department code (2), roll (3), for example 25101001 (BR-04). Never changes |
| UserAccountId | int | No | UX | sec.UserAccount.Id | the student's account; its user name is the student ID (SEC1) |
| AdmissionBatchId | int | No | FK | aca.Batch.Id | the batch of the admission. Never changes: the 7 years (BR-02) and the merit position (BR-26) count from it |
| SectionId | int | No | FK | aca.Section.Id | the current section. Denormalized: the section of the placement in force in `stu.StudentPlacement`, because every list filters on it (FR-STU-17) |
| Status | nvarchar(30) | No | IX | | Active, AwaitingReadmission, Suspended, Withdrawn, StudentshipCancelled, Expelled, Graduated, Alumni (BR-44, Section 6). Denormalized: the status in force in `stu.StudentStatusHistory`, because registration, dues, exam entry and every list check it (FR-STU-04) |
| AdmissionDate | date | No | | | |
| EarlierReadmissions | tinyint | No | | | readmissions before go-live. No default: the import must give the number, and the admission writes 0. STU2 adds its own to the limit of BR-24 |
| NameEnglish | nvarchar(200) | No | IX | | as on the SSC certificate; also written to `UserAccount.DisplayName` (SEC1, open point 3) |
| NameBangla | nvarchar(200) | Yes | | | |
| FatherName | nvarchar(200) | No | | | |
| MotherName | nvarchar(200) | No | | | |
| DateOfBirth | date | No | | | |
| Gender | nvarchar(30) | No | | | Male, Female, Other |
| Nationality | nvarchar(50) | No | | | default Bangladeshi (BR-27) |
| BloodGroup | nvarchar(3) | Yes | | | optional: A+, A-, B+, B-, AB+, AB-, O+, O- |
| IdentityNumberType | nvarchar(30) | Yes | | | NationalId, BirthRegistration |
| IdentityNumberCiphertext | varbinary(64) | Yes | | | the NID or birth registration number: key version (1 byte), nonce (12), encrypted number, tag (16), AES-256-GCM with the associated data `stu.Student:{StudentId}`, so a copied value does not work in another row (NFR-PRV-02) |
| PresentAddress | nvarchar(500) | Yes | | | |
| PermanentAddress | nvarchar(500) | Yes | | | |
| GuardianName | nvarchar(200) | Yes | | | |
| GuardianRelation | nvarchar(50) | Yes | | | |
| GuardianMobile | nvarchar(20) | Yes | | | |
| EmergencyContactName | nvarchar(200) | Yes | | | not on the application form, so it is added after the admission (open point 4) |
| EmergencyContactRelation | nvarchar(50) | Yes | | | |
| EmergencyContactMobile | nvarchar(20) | Yes | | | |
| PhotoDocumentId | int | Yes | FK | sec.UploadedDocument.Id | category Photo |
| SignatureDocumentId | int | Yes | FK | sec.UploadedDocument.Id | category Signature |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a migrated student |

Indexes: `UX_Student_UserAccountId`, `IX_Student_AdmissionBatchId`, `IX_Student_SectionId_Status`, `IX_Student_Status`,
`IX_Student_NameEnglish`, `IX_Student_PhotoDocumentId`, `IX_Student_SignatureDocumentId`, `IX_Student_ImportBatchId`.
Check constraints:

- `CK_Student_StudentId`: 8 digits, and the last three are not `000`.
- `CK_Student_Status`, `CK_Student_Gender`, `CK_Student_BloodGroup`, `CK_Student_IdentityNumberType`: the values above.
- `CK_Student_IdentityNumber`: `IdentityNumberType` and `IdentityNumberCiphertext` are both null or both set.
- `CK_Student_EmergencyContact`: its three columns are all null or all set.
- `CK_Student_Complete`: `ImportBatchId` is set, or NameBangla, IdentityNumberType, PresentAddress, PermanentAddress, the three
  guardian columns, PhotoDocumentId and SignatureDocumentId are all set. Only a migrated student may have gaps (open point 3).

Seed data: none.

- **The roll** is the last three digits of the ID, so it is not stored again. The Facade checks that the year, intake and
  department code of the ID are those of `AdmissionBatchId`, whose department has one program (ACA1, open point 1).
- **The current batch, program, department and curriculum version** follow from `SectionId` and are not stored. A readmitted
  student therefore gets the curriculum of the new batch with the new section (BR-24, BR-05).
- **The year and semester** follow from the admission year of the current batch and today's semester; the list turns this filter
  into a filter on the batch. A student who is not enrolled is shown with the status and the expected return instead.
- **The NID** is read only by the Registrar's office, each time with an audit entry. Being encrypted, it cannot be searched, and
  no requirement asks for that. The audit log says only that it changed.
- **ID card data** (FR-STU-01) is the name, ID, program, batch, blood group, emergency contact, photo and signature of this row,
  and the last day of the 7 years (BR-02). Nothing is stored twice; the cards issued come with STU2 (FR-STU-18, FR-STU-22).

### stu.StudentStatusHistory

Purpose: every change of the status, following the status history pattern. Requirements: FR-STU-03, FR-STU-04, BR-41, BR-42,
BR-44. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| OldStatus | nvarchar(30) | Yes | | | null for the first row, made with the student |
| NewStatus | nvarchar(30) | No | IX | | the values of `stu.Student.Status` |
| EffectiveDate | date | No | | | today or earlier |
| Reason | nvarchar(500) | Yes | | | required, except for an original first row |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | required, except for an original first row with the status Active |
| SuspendedUntil | date | Yes | | | the last day of a suspension; only for Suspended. Stored only here: STU2 refers to this row |
| ReturnYear | smallint | Yes | | | the calendar year of the expected return semester (FR-STU-04); for AwaitingReadmission and Suspended |
| ReturnSemester | tinyint | Yes | | | 1 or 2. The semester may lie too far ahead to have an `aca.AcademicTerm` row, so this is no foreign key |
| CorrectsId | int | Yes | FK | stu.StudentStatusHistory.Id | the row that this one replaces, with the same two statuses (one exception below) |
| ReversesId | int | Yes | FK | stu.StudentStatusHistory.Id | the wrong row that this one takes back, with its two statuses the other way round (BR-42) |

Indexes: `IX_StudentStatusHistory_StudentId_EffectiveDate`, `IX_StudentStatusHistory_NewStatus_EffectiveDate` (the report of
status changes), `IX_StudentStatusHistory_ApprovalRecordId`, `UX_StudentStatusHistory_First` (unique on StudentId, where
`OldStatus IS NULL AND CorrectsId IS NULL`), `UX_StudentStatusHistory_CorrectsId`, `UX_StudentStatusHistory_ReversesId` (both
unique, where not null).
Check constraints:

- `CK_StudentStatusHistory_OldStatus`, `CK_StudentStatusHistory_NewStatus`: the eight values.
- `CK_StudentStatusHistory_Change`: `OldStatus IS NULL OR OldStatus <> NewStatus`.
- `CK_StudentStatusHistory_Reason`: `Reason IS NOT NULL OR (OldStatus IS NULL AND CorrectsId IS NULL)`.
- `CK_StudentStatusHistory_Approval`: `ApprovalRecordId IS NOT NULL OR (OldStatus IS NULL AND NewStatus = 'Active' AND
  CorrectsId IS NULL)`.
- `CK_StudentStatusHistory_SuspendedUntil`: set and later than `EffectiveDate` when `NewStatus = 'Suspended'`, otherwise null.
- `CK_StudentStatusHistory_Return`: both return columns are set when `NewStatus` is AwaitingReadmission or Suspended, otherwise
  both are null; `ReturnYear BETWEEN 2000 AND 2100` and `ReturnSemester IN (1, 2)`.
- `CK_StudentStatusHistory_Link`: `CorrectsId` and `ReversesId` are not both set, and `ReversesId` needs an `OldStatus`.

Seed data: none.

- **Order.** A new row starts from the status in force (`OldStatus`), and its date is not before the date in force. The status
  in force is therefore the `NewStatus` of the newest row without a `CorrectsId`, or of its correction. A correcting row takes
  the place of the row it replaces and never becomes the newest one; its date stays between those of the rows before and after.
- **Allowed changes** are those of the state diagram in Section 6, with the additions of open point 1.
- **A wrong status** is taken back with a row that refers to it (`ReversesId`); only the newest row can be taken back. Reports
  of status changes leave out both rows.
- **A wrong date or return semester**, or a decision that moves the end of a suspension, is a correcting row. Both kinds need
  their own reason and approval reference.
- **A migrated student with a wrong first status** has no earlier status to go back to. As long as no other row follows, the
  correcting row may therefore have another `NewStatus`.

Rows are never changed or deleted. The user is `CreatedBy`. The row and the new `Student.Status` are saved in one transaction
(SR-11, SR-12); a parallel change of the same student fails on the `RowVersion` of `stu.Student`.

### stu.StudentPlacement

Purpose: every batch and section a student has belonged to, with dates and reasons. Requirements: FR-STU-05, FR-STU-06, BR-03,
BR-24, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| SectionId | int | No | FK | aca.Section.Id | the batch follows from the section |
| Cause | nvarchar(30) | No | | | Admission, Migration, Readmission, SuspensionReturn, SectionChange |
| StartDate | date | No | | | first day in this section, today or earlier; it ends the day before the next one starts. Never before the start of the placement in force |
| Reason | nvarchar(500) | Yes | | | required, except for an original first row |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | required, except for an original first row: the Chairman's approval of a section change, or the approval of the readmission or return |
| CorrectsId | int | Yes | FK | stu.StudentPlacement.Id | a row with a wrong date that this one replaces, with the same section and cause |

Indexes: `IX_StudentPlacement_StudentId_StartDate`, `IX_StudentPlacement_SectionId_StartDate`,
`IX_StudentPlacement_ApprovalRecordId`, `UX_StudentPlacement_First` (unique on StudentId, where `Cause IN ('Admission',
'Migration') AND CorrectsId IS NULL`), `UX_StudentPlacement_CorrectsId` (unique, where not null).
Check constraints: `CK_StudentPlacement_Cause`: the values above; `CK_StudentPlacement_Approval`: `(Cause IN ('Admission',
'Migration') AND CorrectsId IS NULL) OR (ApprovalRecordId IS NOT NULL AND Reason IS NOT NULL)`.
Seed data: none.

- The placement in force is the newest row without a `CorrectsId`, because no row starts before the one in force. A correcting
  row takes the place of the row it replaces, and its date stays between those of the rows before and after. The placement in
  force and `Student.SectionId` are saved in one transaction.
- A SectionChange stays in the same batch, and only the Department Coordinator makes it, with the Chairman's approval (type
  SECT). Another batch needs a readmission or a return from suspension, which STU2 adds.
- **Capacity (BR-03).** The Facade refuses a placement that would bring a section above `Section.Capacity` plus
  `ACA.SectionOverflowTolerance`. It counts the students whose status is Active or Suspended (open point 2) and writes the
  section's batch in the same save, so that two changes at the same moment cannot both take the last seat. The same check runs
  when a status that does not count is taken back to one that does. If the section is full by then, the student goes to another
  section of the batch in the same step, as a SectionChange with the Chairman's approval.
- Migration is the placement at go-live, dated on the admission or, after a readmission, on the day the student joined that
  batch. Earlier sections stay in the paper files.

## Tables: background of the student

### stu.StudentPriorExam

Purpose: the SSC and HSC results, or their equivalents. Requirements: FR-STU-01, Section 11.2, BR-27. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| ExamLevel | nvarchar(30) | No | | | SSC, HSC: the level it counts as |
| ExamName | nvarchar(30) | No | | | SSC, Dakhil, OLevel, HSC, Alim, Diploma, ALevel, Foreign |
| Board | nvarchar(150) | No | | | board or examining body |
| RollNo | nvarchar(30) | Yes | | | required for an examination of a Bangladeshi board; the Facade checks this |
| RegistrationNo | nvarchar(30) | Yes | | | the same |
| PassingYear | smallint | No | | | |
| GroupName | nvarchar(50) | Yes | | | for example Science; none for O and A Level |
| Gpa | decimal(3,2) | No | | | for O and A Level and foreign results the equivalent under BR-27, as approved at the admission |

Indexes: `UX_StudentPriorExam_StudentId_ExamLevel` (unique).
Check constraints: `CK_StudentPriorExam_ExamLevel`; `CK_StudentPriorExam_ExamName`: (SSC level with SSC, Dakhil, OLevel or
Foreign) or (HSC level with HSC, Alim, Diploma, ALevel or Foreign); `CK_StudentPriorExam_PassingYear`: `BETWEEN 1980 AND 2100`;
`CK_StudentPriorExam_Gpa`: `BETWEEN 0 AND 5`.
Seed data: none.

### stu.StudentPriorExamSubject

Purpose: the grade of each subject. Requirements: FR-STU-01, Section 11.2. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentPriorExamId | int | No | FK | stu.StudentPriorExam.Id | |
| SubjectName | nvarchar(100) | No | | | |
| LetterGrade | nvarchar(5) | No | | | as on the certificate, for example A+ or A* |
| IsActive | bit | No | | | default 1; off for a line entered by mistake, which is then no longer shown |

Indexes: `UX_StudentPriorExamSubject_StudentPriorExamId_SubjectName` (unique).
Check constraints: none.
Seed data: none.

### stu.StudentDocument

Purpose: the certificate scans and other uploaded documents of a student. Requirements: FR-STU-01, SR-20, NFR-PRV-01. Audited:
yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| UploadedDocumentId | int | No | UX | sec.UploadedDocument.Id | category CertificateScan |
| Title | nvarchar(200) | No | | | for example "HSC certificate" |
| IsActive | bit | No | | | default 1; off for a file added by mistake |

Indexes: `IX_StudentDocument_StudentId`, `UX_StudentDocument_UploadedDocumentId`.
Check constraints: none.
Seed data: none.

The photo and the signature are not here, because a student has one of each. Every opening of a document is logged (NFR-PRV-01).

### stu.StudentRecordChange

Purpose: the paper approval behind a change of the student record. Requirements: FR-STU-16, BR-41, SR-14. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | type RECO |
| Reason | nvarchar(500) | No | | | for example "name corrected after the board corrected the certificate" |

Indexes: `IX_StudentRecordChange_StudentId`, `IX_StudentRecordChange_ApprovalRecordId`.
Check constraints: none.
Seed data: none.

It is saved in the same transaction as the change of the student, the prior exams, the documents or the email address of the
account (open point 10). The old and new values are in the audit log and are not repeated here. Rows are never changed or
deleted. Open point 5 says which entries need no approval.

## Audit log

Changes to all seven tables go to the audit log, with the old and new values. The imported rows of a file are logged as one
entry per import, as in ACA1.

- The value of `IdentityNumberCiphertext` is never logged, only that it changed.
- The Controller and the System Administrator may read the audit log (NFR-SEC-06) but not this personal data. For a reader
  without `STU.PersonalData.View` the log page therefore shows "changed" instead of the values of DateOfBirth, FatherName,
  MotherName, the two addresses, the three guardian columns, the three emergency contact columns and BloodGroup of
  `stu.Student`, and of every column of StudentPriorExam and StudentPriorExamSubject (NFR-PRV-01).

## Permissions (seed of sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| STU.Student.View | Registrar, ControllerOfExaminations, ExamOfficeStaff, DepartmentChairman, DepartmentCoordinator, Accountant |
| STU.PersonalData.View | Registrar, DepartmentChairman, DepartmentCoordinator |
| STU.Student.Export (export) | Registrar, DepartmentChairman |
| STU.Student.Edit | Registrar |
| STU.IdentityNumber.View | Registrar (NFR-PRV-02; the Facade refuses any other role) |
| STU.Status.Change | Registrar, ControllerOfExaminations (only to Graduated, BR-44; the Facade checks it) |
| STU.Section.Change | DepartmentCoordinator |

- A department role sees and changes only the students whose current batch is in its department (SR-04).
- `STU.Student.View` opens the list and the header of a student: name, ID, batch, section and status. The personal data (birth,
  parents, addresses, guardian, emergency contact, prior exams, documents) also needs `STU.PersonalData.View` (NFR-PRV-01).
- A student sees their own record without a permission. Teachers and mentors get their own class lists with ACA2 and FAC2.

## Relationships

The `CreatedBy` and `UpdatedBy` links to `UserAccount` are left out.

```mermaid
erDiagram
    UserAccount ||--o| Student : "signs in as"
    Batch ||--o{ Student : "admitted with"
    Section ||--o{ Student : "current home of"
    ImportBatch |o--o{ Student : migrated
    UploadedDocument |o--o{ Student : "photo and signature of"
    Student ||--o{ StudentStatusHistory : has
    ApprovalRecord |o--o{ StudentStatusHistory : authorises
    StudentStatusHistory |o--o| StudentStatusHistory : "corrects or reverses"
    Student ||--o{ StudentPlacement : has
    Section ||--o{ StudentPlacement : "home in"
    ApprovalRecord |o--o{ StudentPlacement : authorises
    StudentPlacement |o--o| StudentPlacement : corrects
    Student ||--o{ StudentPriorExam : passed
    StudentPriorExam ||--o{ StudentPriorExamSubject : "graded in"
    Student ||--o{ StudentDocument : owns
    UploadedDocument ||--o| StudentDocument : stores
    Student ||--o{ StudentRecordChange : "changed by"
    ApprovalRecord ||--o{ StudentRecordChange : authorises
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-STU-01 | Student, StudentPriorExam, StudentPriorExamSubject, StudentDocument; email and mobile in UserAccount |
| FR-STU-02, BR-04 | Student.StudentId as the primary key of every reference to a student; the roll is part of it |
| FR-STU-03, BR-44, Section 6 | Student.Status, StudentStatusHistory; `STU.Status.Change` |
| FR-STU-04 | Student.Status, which ACA2, FIN1 and EXM1 check before a registration, a due or an exam entry; ReturnYear and ReturnSemester |
| FR-STU-05 | Student.AdmissionBatchId and SectionId, StudentPlacement |
| FR-STU-06, BR-03 | StudentPlacement with the cause SectionChange and its approval; `Section.Capacity`; `ACA.SectionOverflowTolerance` |
| FR-STU-15 | the profile and the status; every other part of the portal comes with its own module |
| FR-STU-16 | PresentAddress, PermanentAddress and PhotoDocumentId; the phone in UserAccount; StudentRecordChange for every other change, also of the email |
| FR-STU-17 | the primary key and the indexes on NameEnglish, SectionId and Status; department and batch through Section and Batch |
| BR-02 | AdmissionBatchId with `ACA.MaximumDurationYears`; the warnings come with STU2 (FR-STU-14) |
| BR-24, BR-26 | EarlierReadmissions and the placements with the cause Readmission; the rest comes with STU2 |
| FR-SEC-10 | the students of a department, through Section, Batch and Program |
| FR-SEC-14 (IMPORT-2) | ImportBatchId, EarlierReadmissions, the cause Migration; opening balances come with FIN1 |
| NFR-PRV-01, NFR-PRV-02 | IdentityNumberCiphertext, `STU.IdentityNumber.View`, `STU.PersonalData.View`, the document category of each file |
| Section 11.1 | Student, status history and batch and section history are here; the other seven entities come with STU2 |
| Section 12.1 reports | status changes: StudentStatusHistory; section lists: SectionId and Status; annual statistics by gender: Student.Gender. The other student reports come with STU2 |

## Open points for the product owner

Approving STU1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Two changes that Section 6 does not draw.** The system allows exactly the changes of the state diagram. Two cases are
   missing there. Proposed: add Awaiting readmission → Withdrawn, for a student who decides to leave while waiting, and
   Suspended → Studentship cancelled, for a student who reaches the 7-year limit during a suspension (FR-STU-13). Taking back a
   wrong entry is not a change of status but a correction (BR-42), and it is possible from every status. If you accept, please
   add the two to Section 6.
2. **Who counts in the capacity of a section?** Proposed: Active and Suspended students, because a suspended student may return
   to the same section (FR-STU-11). A student who awaits readmission no longer counts: they will join another batch. They are
   still listed with their last section until then.
3. **Missing data of migrated students.** Old paper files may lack, for example, a photo. Proposed: the import needs only the
   ID, the names of the student and both parents, date of birth, gender, admission date, section, number of earlier readmissions
   and status; for a student who awaits readmission or is suspended also the return semester, the end of the suspension and the
   approval reference. It refuses 0 earlier readmissions when the batch is not the one of the admission. The Registrar's office
   fills the gaps later, and the list can show who has any. A student admitted through the system must have everything that
   Section 11.2 calls mandatory.
4. **Emergency contact.** Section 11.2 asks for it only from students, so the application form does not have it. Proposed: the
   Registrar's office enters it after the admission, because FR-STU-16 does not let students change it.
5. **Entries without a paper approval.** FR-STU-16 asks for one for every change by the registry. Proposed exception: filling an
   empty field of a migrated student, and entering the emergency contact for the first time, because nothing that was approved
   changes. Both go to the audit log. Every later change needs the approval.
6. **NID numbers of migrated students.** Only the Registrar's office may see them (NFR-PRV-02), but the System Administrator
   runs the imports, and an error report would show a wrong number in plain text. Proposed: the student file has no column for
   them, and the Registrar's office enters them on the student's page. If that is too much work for all running batches, say so:
   then a separate import that only the Registrar can run is designed as a new key.
7. **The student keeps a copy of the application data.** Proposed: the admission closure copies it into the tables above. The
   application stays as it was submitted, as the evidence for the eligibility check (BR-27), while the student's data may change
   later.
8. **Statuses of migrated students other than Active.** Proposed: also these need an approval reference, recorded before the
   import, as you accepted for old curricula (ACA1, open point 7).
9. **A student changes their phone** (FR-STU-16). The phone can receive the link for a new password, so whoever changes it can
   take over the account. Proposed: the student confirms with the current password, the change is logged, a notice goes to the
   email address, and a new number receives no such link before it is verified with a code. While SMS is off (Q-02) nothing is
   sent to it anyway.
10. **Who changes a student's email?** FR-STU-16 gives every other change to the registry, but only the System Administrator may
    change the email of an account, because it can receive the link for a new password (Q-10). Proposed: the System
    Administrator changes it, and for a student the system asks for the approval reference and stores it in
    `stu.StudentRecordChange`. The new address must be verified again.
11. **Which address may the student change?** FR-STU-16 says only "address". Proposed: the present and the permanent one.
12. **Registry staff.** FR-STU-16 names "registry staff", but Section 3 has only the role Registrar. Proposed: the officers of
    the registry get the role Registrar. A role with fewer rights would be a new role in the permission matrix; say so if you
    want one.
13. **A new key, `PersonalData__Key`** (32 random bytes in Base64, with `PersonalData__KeyVersion`), encrypts the NID and birth
    registration numbers. It is set like `FileStore__Key` and kept apart from the backups. Without it these numbers cannot be
    read.
14. **Who may export the student list** is not stated. Proposed: the Registrar for the university and the Chairman for the own
    department. The Controller and the Accountant export their own lists later.

## STU2: readmission, clearance, requests and graduation (Draft)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-STU-07 to FR-STU-14, FR-STU-18 to FR-STU-22; BR-02, BR-23 to BR-26, BR-38, BR-41 to BR-44; the "Clearance offices" of
  Section 13; UR-13, UR-20, UR-29, UR-31, UR-37; the other student reports of Section 12.1
- Depends on approved keys: SEC1, ACA1, FAC1, STU1
- **Needs before its migration:** ACA2 (registrations), FIN1 (`fin.Due`) and EXM1 (`exm.SemesterResult`, `exm.IssuedDocument`). ACA2 and FIN1 are designed and wait for approval; `fin.Due` is the name that this design expects, and only the foreign keys marked "FIN1" change if it gets another one
- Size: 13 new tables, new seed rows (14 permissions with their matrix rows, 1 approval type, 1 clearance list with 5 entries). One existing
  table changes: `stu.StudentPlacement` gets one more cause (see "A wrong readmission")

How it works:

1. **Lists that the system makes** are computed at every request and not stored: the dis-collegiate students, those who missed the examinations (FR-STU-09), those who meet a
   cancellation cause (FR-STU-13), the students near the 7-year limit (FR-STU-14) and the candidates for the degree (FR-STU-20). A row is saved only when somebody decides
   something. The promotion check is the exception, because its result must stay as it was on that day.
2. **Every status goes through STU1.** Each step below writes the row in `stu.StudentStatusHistory`, and where the student moves also the one in `stu.StudentPlacement`, in the same
   transaction. The tables here refer to those rows and do not repeat their dates.
3. **A suspension** has no table of its own. Its end and the expected return are in the status history (STU1). A return without a missed semester is a new status there; a return after
   missed semesters is a readmission with the cause SuspensionReturn (FR-STU-11).
4. **Conferment** (FR-STU-21) is one decision of the Syndicate for many graduates: one approval record of the type CONF, to which each `stu.Graduation` refers.

### Tables of STU2

All tables are audited (`CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy`, `RowVersion`), and all foreign keys are `ON DELETE NO ACTION`. No row is ever deleted (BR-42). Every
change that concerns one student also writes `stu.Student`, so its `RowVersion` finds two people who decide at the same moment (SR-12).

#### stu.MedicalCase (new)

Purpose: the medical certificate of a student who missed all semester-final examinations. Requirements: FR-STU-09, BR-17, BR-24. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | the semester of the missed examinations |
| SubmittedOn | date | No | | | within `STU.MedicalCaseDeadlineDays` working days after the last examination |
| CertificateDocumentId | int | No | FK | sec.UploadedDocument.Id | |
| Status | nvarchar(30) | No | IX | | Submitted, Approved, Refused |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type MEDC; required once Approved (BR-41) |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | the Chairman (open point 1) |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |

Indexes: `UX_MedicalCase_StudentId_AcademicTermId` (unique, where `Status <> 'Refused'`), `IX_MedicalCase_StudentId`, `IX_MedicalCase_AcademicTermId`, `IX_MedicalCase_Status`,
`IX_MedicalCase_CertificateDocumentId`, `IX_MedicalCase_ApprovalRecordId`, `IX_MedicalCase_DecidedBy`.
Check constraints: `CK_MedicalCase_Status`; `CK_MedicalCase_Decided`: `DecidedBy` and `DecidedAt` are both null for Submitted and both set otherwise; `CK_MedicalCase_Approved`: `Status <> 'Approved' OR
ApprovalRecordId IS NOT NULL`; `CK_MedicalCase_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`; `CK_MedicalCase_NotOwnApproval`: `DecidedBy <> CreatedBy` (BR-43).
Seed data: none.

While a case is open or approved, the results of that semester are not published as F for this student (BR-17).

#### stu.PromotionCheck (new)

Purpose: the outcome of the promotion rule for a student after a Semester 2 result. Requirements: FR-STU-08, BR-23, Section 12.1. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| SemesterResultId | int | No | UX | exm.SemesterResult.Id | the version that was checked; the year follows from it. A corrected result gets a new check |
| Threshold | decimal(3,2) | No | | | Denormalized: the parameter as it was for this batch (SR-03) |
| Achieved | decimal(3,2) | No | | | Denormalized: the GPA of Year 1 or the CGPA of Year 2 and 3 |
| IsPromoted | bit | No | IX | | Denormalized: the outcome, kept with the two values it came from |
| ConfirmedBy | int | Yes | FK | sec.UserAccount.Id | the Registrar, who confirms the students that failed |
| ConfirmedAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_PromotionCheck_SemesterResultId`, `IX_PromotionCheck_StudentId`, `IX_PromotionCheck_IsPromoted_ConfirmedAt`, `IX_PromotionCheck_ConfirmedBy`.
Check constraints: `CK_PromotionCheck_Outcome`: `IsPromoted = 1` exactly when `Achieved >= Threshold`; `CK_PromotionCheck_Confirmed`: `ConfirmedBy` and `ConfirmedAt` are both null or both set, and set
only when `IsPromoted = 0`.
Seed data: none.

- A semester whose GPA is still empty (EXM1, open point 8) is checked when it gets one.
- The Registrar's list shows only failed checks of the **current** version of a result, of students without a readmission for that year. When a corrected result still fails, an open readmission is moved to the new check. When it now
  passes, an open readmission is cancelled, and a placed one is taken back ("A wrong readmission").

#### stu.Readmission (new)

Purpose: a readmission, from the request to the new section. Requirements: FR-STU-07 to FR-STU-11, FR-STU-13, BR-24, BR-41, UR-13, UR-20, UR-31. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| Cause | nvarchar(30) | No | IX | | PromotionFailed, DisCollegiate, MedicalCase, NotRegistered, NotEligibleToSit (unpaid dues or no entry form), SemesterCancelled (BR-35), SuspensionReturn |
| RepeatYearNo | tinyint | No | | | the year and semester from which the student repeats |
| RepeatSemesterNo | tinyint | No | | | |
| PromotionCheckId | int | Yes | FK | stu.PromotionCheck.Id | for PromotionFailed |
| MedicalCaseId | int | Yes | FK | stu.MedicalCase.Id | for MedicalCase |
| Status | nvarchar(30) | No | IX | | Applied (by the student in the portal, UR-13), Requested, Approved, Placed, Refused, Cancelled |
| RecommendationRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type READ, from the Academic Committee; not needed for SuspensionReturn |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type READ, from the Registrar; required once Approved |
| DecisionReason | nvarchar(500) | Yes | | | required for Refused and Cancelled |
| AwaitingStatusId | int | Yes | FK | stu.StudentStatusHistory.Id | the row that set Awaiting readmission |
| PlacementId | int | Yes | FK | stu.StudentPlacement.Id | the new section; the batch and curriculum follow from it |
| FeeDueId | int | Yes | FK | fin.Due.Id | FIN1. The readmission fee |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a student who was awaiting readmission at go-live, whose decision was made before |

Indexes: `UX_Readmission_StudentId_Open` (unique on StudentId, where `Status IN ('Applied', 'Requested', 'Approved')`), `IX_Readmission_StudentId`, `IX_Readmission_Status_Cause`,
`UX_Readmission_PromotionCheckId` (unique, where `PromotionCheckId IS NOT NULL AND Status <> 'Refused' AND Status <> 'Cancelled'`), `UX_Readmission_MedicalCaseId` (the same with MedicalCaseId), `IX_Readmission_ImportBatchId`, `IX_Readmission_RecommendationRecordId`,
`IX_Readmission_ApprovalRecordId`, `UX_Readmission_AwaitingStatusId`, `UX_Readmission_PlacementId` and `UX_Readmission_FeeDueId` (each unique, where not null).
Check constraints: `CK_Readmission_Cause`; `CK_Readmission_Status`; `CK_Readmission_Repeat`: `RepeatYearNo BETWEEN 1 AND 4 AND RepeatSemesterNo IN (1, 2)`; `CK_Readmission_Source`: `PromotionCheckId` is set
only for PromotionFailed and `MedicalCaseId` only for MedicalCase, and each is required there unless `ImportBatchId` is set; `CK_Readmission_FromYearStart`: `Cause <> 'PromotionFailed' OR RepeatSemesterNo = 1`; `CK_Readmission_Approved`:
`Status NOT IN ('Approved', 'Placed') OR (ApprovalRecordId IS NOT NULL AND AwaitingStatusId IS NOT NULL AND (RecommendationRecordId IS NOT NULL OR Cause = 'SuspensionReturn' OR ImportBatchId IS NOT NULL))`;
`CK_Readmission_Placed`: `(Status <> 'Placed' OR PlacementId IS NOT NULL) AND (PlacementId IS NULL OR Status IN ('Placed', 'Cancelled'))`; `CK_Readmission_Reason`: `Status NOT IN ('Refused', 'Cancelled') OR DecisionReason IS NOT NULL`.
Seed data: none.

- **The limit** (BR-24): `Student.EarlierReadmissions` plus the rows with the status Approved or Placed may not exceed `STU.ReadmissionsAllowed`. The third request is refused, and the student appears in the list for
  cancellation. Every cause counts (open point 2). `EarlierReadmissions` holds only those that were finished before go-live; a student who was still waiting then gets a row here, which counts itself.
- **The approval** sets Awaiting readmission with the expected return, cancels the open registrations and their unpaid dues, and gives the results of the repeated semesters a new version with the status Cancelled
  (EXM1), in one transaction.
- **The placement** runs when the next batch reaches the semester. It chooses the section with the fewest students within the capacity of BR-03; the Registrar sees each student for whom there is no seat. It also creates the
  registration and dues, sets Active and tells the student and the Chairman.
- **Who starts it.** The Coordinator records a request, also from an application of the student (FR-STU-07, UR-13). The Registrar's own steps make the row directly: the confirmation of failed promotions (FR-STU-08), a return from
  suspension (FR-STU-11) and a cancellation case (FR-STU-13). This does not break BR-43, because the approval is the paper decision named in `ApprovalRecordId`, not the click of the person who enters it.
- **The 7 years** keep running (BR-02). When the repeated semesters would end after the limit, the Registrar sees a warning before approving. The system does not refuse, because no rule says so.
- **Leaving while waiting.** A withdrawal or cancellation of the studentship cancels the open readmission in the same transaction, and the placement takes only students whose status is Awaiting readmission. If the withdrawal is taken back,
  a new readmission is recorded.
- **A wrong readmission** that was already placed, for example after a corrected result, becomes Cancelled and keeps its `PlacementId`; it no longer counts toward the limit. The student goes back to the old batch with a new placement of
  the cause `ReadmissionReversal`, which the migration of STU2 adds to `CK_StudentPlacement_Cause`, with a seat under BR-03 and an approval of the type READ. The results that the readmission cancelled get a new version with their old values
  (EXM1, cause Correction), and the registration in the new batch is closed.

#### stu.CancellationCase (new)

Purpose: the decision of the Registrar on a student who meets a cancellation cause. Requirements: FR-STU-13, BR-44, BR-41. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| Cause | nvarchar(30) | No | IX | | ReadmissionLimit, MaximumDuration, RetakesExhausted, NotRegistered |
| Facts | nvarchar(500) | No | | | Denormalized: what the list showed on that day, for example the course and its attempts |
| Decision | nvarchar(30) | No | | | StudentshipCancelled, Readmission |
| StudentStatusHistoryId | int | Yes | FK | stu.StudentStatusHistory.Id | the cancellation, with its reason and approval reference |
| ReadmissionId | int | Yes | FK | stu.Readmission.Id | |

Indexes: `IX_CancellationCase_StudentId`, `IX_CancellationCase_Cause`, `UX_CancellationCase_StudentStatusHistoryId` and `UX_CancellationCase_ReadmissionId` (each unique, where not null).
Check constraints: `CK_CancellationCase_Cause`; `CK_CancellationCase_Decision`; `CK_CancellationCase_Result`: `StudentStatusHistoryId` is set and `ReadmissionId` null for StudentshipCancelled, and the opposite for
Readmission; `CK_CancellationCase_Readmission`: `Decision <> 'Readmission' OR Cause = 'NotRegistered'`, because BR-24 allows a readmission only for this cause.
Seed data: none.

A cancellation that is taken back (STU1) leaves this row as it is. The student is on the list again while the cause holds.

#### stu.ClearanceList (new)

Purpose: the versions of the list of offices that give clearance. Requirements: FR-STU-19, BR-38, SR-03, Section 13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| VersionNo | int | No | UX | | 1, 2, 3 ... |
| EffectiveFrom | date | No | | | today or later; requests that are open keep their version |
| SupersedesId | int | Yes | FK | stu.ClearanceList.Id | a version with the same `EffectiveFrom` that this one replaces before it takes effect |
| IsCurrent | bit | No | | | 0 once replaced in that way. Denormalized: versioning pattern (SR-03) |
| Reason | nvarchar(500) | Yes | | | required after version 1 |

Indexes: `UX_ClearanceList_VersionNo`, `UX_ClearanceList_EffectiveFrom` (unique, where `IsCurrent = 1`), `UX_ClearanceList_SupersedesId` (unique, where not null).
Check constraints: `CK_ClearanceList_VersionNo`: `>= 1`; `CK_ClearanceList_Reason`: `VersionNo = 1 OR Reason IS NOT NULL`.
Seed data: version 1, effective from 2000-01-01.

#### stu.ClearanceListEntry (new)

Purpose: one office of a version. Requirements: FR-STU-19, BR-38. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ClearanceListId | int | No | FK | stu.ClearanceList.Id | |
| OfficeId | int | Yes | FK | fac.Office.Id | null: the student's own department (FAC1) |
| IsAutomatic | bit | No | | | 1: given by the system when no due is unpaid (FR-STU-19) |
| SortOrder | tinyint | No | | | |

Indexes: `UX_ClearanceListEntry_ClearanceListId_OfficeId` (unique; two nulls are equal, so the department appears once), `IX_ClearanceListEntry_OfficeId`.
Check constraints: `CK_ClearanceListEntry_Automatic`: `IsAutomatic = 0 OR OfficeId IS NOT NULL`.
Seed data: ACC (automatic), LIB, HALL, the department, COE. The Facade allows `IsAutomatic` only for the Accounts Office.

#### stu.ClearanceRequest (new)

Purpose: the clearance of a student for a certificate or a withdrawal. Requirements: FR-STU-12, FR-STU-19, FR-STU-20, BR-38. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| Purpose | nvarchar(30) | No | | | Graduation, Withdrawal |
| ClearanceListId | int | No | FK | stu.ClearanceList.Id | the version of the day of the request |
| CancelledAt | datetimeoffset(0) | Yes | | | no longer valid; also possible after it was completed |
| CompletedAt | datetimeoffset(0) | Yes | IX | | when the last office gave clearance. Denormalized: the list of finished requests filters on it |

Indexes: `UX_ClearanceRequest_StudentId_Purpose` (unique, where `CancelledAt IS NULL`), `IX_ClearanceRequest_StudentId`, `IX_ClearanceRequest_ClearanceListId`, `IX_ClearanceRequest_CompletedAt`.
Check constraints: `CK_ClearanceRequest_Purpose`; `CK_ClearanceRequest_End`: `CancelledAt IS NULL OR CompletedAt IS NULL OR CancelledAt >= CompletedAt`.
Seed data: none.

A clearance is cancelled in the same transaction when its withdrawal is taken back or refused, and when a recorded withdrawal or a graduation is taken back in the status history. The next application or graduation gets a new one.

#### stu.ClearanceItem (new)

Purpose: the answer of one office. Requirements: FR-STU-19, BR-38, UR-37. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ClearanceRequestId | int | No | FK | stu.ClearanceRequest.Id | |
| ClearanceListEntryId | int | No | FK | stu.ClearanceListEntry.Id | of the version of the request; the Facade checks this |
| Status | nvarchar(30) | No | | | Waiting, Given, Refused |
| Reason | nvarchar(500) | Yes | | | required when Refused; what the student must do |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | null when the system gave it |
| DecidedAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_ClearanceItem_ClearanceRequestId_ClearanceListEntryId` (unique), `IX_ClearanceItem_ClearanceListEntryId_Status` (the work list of an office), `IX_ClearanceItem_DecidedBy`.
Check constraints: `CK_ClearanceItem_Status`; `CK_ClearanceItem_Decided`: `DecidedAt` is null exactly when the status is Waiting, and then `DecidedBy` is null too; `CK_ClearanceItem_Refused`: `Status <> 'Refused' OR
(Reason IS NOT NULL AND DecidedBy IS NOT NULL)`.
Seed data: none.

A refused item is given later in the same row; the audit log keeps the refusal. The accounts clearance is checked again when the certificate is issued or the withdrawal is recorded, because a new due may have come.

#### stu.Withdrawal (new)

Purpose: the application of a student to leave. Requirements: FR-STU-12, BR-44, UR-13, UR-31. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| AppliedAt | datetimeoffset(0) | No | | | |
| Reason | nvarchar(1000) | No | | | in the words of the student |
| Status | nvarchar(30) | No | IX | | Applied, Recorded, TakenBack, Refused |
| ClearanceRequestId | int | No | FK | stu.ClearanceRequest.Id | made with the application |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |
| StudentStatusHistoryId | int | Yes | FK | stu.StudentStatusHistory.Id | the row that set Withdrawn, with the approval reference |

Indexes: `UX_Withdrawal_StudentId_Open` (unique on StudentId, where `Status = 'Applied'`), `IX_Withdrawal_StudentId`, `IX_Withdrawal_Status`, `UX_Withdrawal_ClearanceRequestId` (unique),
`UX_Withdrawal_StudentStatusHistoryId` (unique, where not null).
Check constraints: `CK_Withdrawal_Status`; `CK_Withdrawal_Recorded`: `StudentStatusHistoryId` is set exactly when the status is Recorded; `CK_Withdrawal_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`.
Seed data: none.

The student applies with the account in the portal, which is the written request of BR-44. The Registrar can record it only when the clearance is complete. When it is taken back or refused, the clearance request is cancelled. Reports leave out a
recorded withdrawal whose status row was taken back later (STU1).

#### stu.DocumentRequest (new)

Purpose: a request for a document or card, which the student can follow. Requirements: FR-STU-18, FR-STU-22, BR-37, UR-13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| RequestType | nvarchar(30) | No | IX | | Transcript, Testimonial, ProvisionalCertificate, OriginalCertificate, DuplicateCertificate, IdCard |
| RequestedAt | datetimeoffset(0) | No | | | |
| Purpose | nvarchar(500) | Yes | | | required for a duplicate and a replacement card: what happened to the first one |
| OriginalDocumentId | int | Yes | FK | exm.IssuedDocument.Id | for a duplicate: the certificate that it repeats |
| OriginalDocumentNote | nvarchar(200) | Yes | | | the same for a certificate from before go-live: its number and date |
| FeeDueId | int | Yes | FK | fin.Due.Id | FIN1. Null when there is no fee |
| Status | nvarchar(30) | No | IX | | Requested, Ready, Delivered, Refused, Cancelled |
| IssuedDocumentId | int | Yes | FK | exm.IssuedDocument.Id | what was issued |
| StudentIdCardId | int | Yes | FK | stu.StudentIdCard.Id | the card, for IdCard |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |
| DeliveredAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_DocumentRequest_StudentId_RequestType_Open` (unique on StudentId, RequestType, OriginalDocumentId, where `Status = 'Requested'`), `IX_DocumentRequest_StudentId`, `IX_DocumentRequest_Status_RequestType` (the work list),
`IX_DocumentRequest_OriginalDocumentId`, `UX_DocumentRequest_FeeDueId`, `UX_DocumentRequest_IssuedDocumentId` and `UX_DocumentRequest_StudentIdCardId` (each unique, where not null).
Check constraints: `CK_DocumentRequest_RequestType`; `CK_DocumentRequest_Status`; `CK_DocumentRequest_Original`: exactly one of `OriginalDocumentId` and `OriginalDocumentNote` is set for
DuplicateCertificate, and none for the other types; `CK_DocumentRequest_Purpose`: `RequestType <> 'DuplicateCertificate' OR Purpose IS NOT NULL`; `CK_DocumentRequest_Result`: for Ready and
Delivered, `StudentIdCardId` is set for IdCard and `IssuedDocumentId` for every other type, and in every other status both are null; `CK_DocumentRequest_Delivered`: `DeliveredAt` is set exactly when the status is Delivered;
`CK_DocumentRequest_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`.
Seed data: none.

Whether the fee is paid is read from the due. The office works on a request only after the payment. An original certificate can be requested only by an Alumnus (FR-STU-21).

#### stu.StudentIdCard (new)

Purpose: every ID card printed for a student. Requirements: FR-STU-22, FR-STU-18, BR-33. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| CardNo | nvarchar(30) | No | UX | | |
| ValidUntil | date | No | | | Denormalized: the last day of the 7 years, as printed (BR-02) |
| PrintedAt | datetimeoffset(0) | Yes | | | null: not in a print file yet |
| CancelledAt | datetimeoffset(0) | Yes | | | lost, damaged or replaced |
| CancellationReason | nvarchar(500) | Yes | | | |

Indexes: `UX_StudentIdCard_CardNo`, `UX_StudentIdCard_StudentId_Valid` (unique on StudentId, where `CancelledAt IS NULL`), `IX_StudentIdCard_StudentId`, `IX_StudentIdCard_PrintedAt`.
Check constraints: `CK_StudentIdCard_Cancelled`: `CancelledAt` and `CancellationReason` are both null or both set.
Seed data: none.

The other data of the card comes from `stu.Student` (STU1). A print file is made on demand and not kept, because it holds personal data.

#### stu.GraduationList (new)

Purpose: the list of graduates of a program that the Controller approves. Requirements: FR-STU-20, FR-EXM-25, FR-EXM-27, BR-25, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ProgramId | int | No | FK | aca.Program.Id | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | the semester whose result made the students eligible |
| ListNo | int | No | | | 1, 2, 3 ... per program and semester, because some finish their clearance later |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type STAT; the reference for the status of everyone on the list |
| ApprovedBy | int | Yes | FK | sec.UserAccount.Id | the Controller |
| ApprovedAt | datetimeoffset(0) | Yes | | | null: a draft |

A scheduled job makes the draft after a final result is published and whenever a clearance is completed. `CreatedBy` is then empty, so the Controller, who also publishes the results, can approve it. The Controller may take students off the
draft but adds nobody by hand.

Indexes: `UX_GraduationList_ProgramId_AcademicTermId_ListNo` (unique), `UX_GraduationList_Draft` (unique on ProgramId, AcademicTermId, where `ApprovedAt IS NULL`), `IX_GraduationList_AcademicTermId`,
`IX_GraduationList_ApprovalRecordId`, `IX_GraduationList_ApprovedBy`.
Check constraints: `CK_GraduationList_ListNo`: `>= 1`; `CK_GraduationList_Approved`: `ApprovalRecordId`, `ApprovedBy` and `ApprovedAt` are all null or all set; `CK_GraduationList_NotOwnApproval`: `ApprovedBy <> CreatedBy` (BR-43).
Seed data: none.

#### stu.Graduation (new)

Purpose: the graduation record of a student. Requirements: FR-STU-20, FR-STU-21, FR-EXM-27, BR-25, BR-26, BR-44. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| GraduationListId | int | Yes | FK | stu.GraduationList.Id | null only for a migrated graduate |
| StudentId | char(8) | No | FK | stu.Student.StudentId | |
| SemesterResultId | int | Yes | FK | exm.SemesterResult.Id | the final result that was checked; null as above |
| ClearanceRequestId | int | Yes | FK | stu.ClearanceRequest.Id | complete, for Graduation; null as above |
| Cgpa | decimal(3,2) | No | | | Denormalized: as approved |
| CreditsEarned | decimal(5,1) | No | | | the same |
| TotalMarks | decimal(8,2) | No | | | the same: the sum over all courses, which breaks ties (BR-26) |
| HasDistinction | bit | No | | | the same: by `STU.DistinctionCgpa` of the batch |
| RemovedAt | datetimeoffset(0) | Yes | | | taken off the draft, or a wrong graduation that was taken back |
| RemovalReason | nvarchar(500) | Yes | | | |
| GraduatedStatusId | int | Yes | FK | stu.StudentStatusHistory.Id | the row that set Graduated |
| ProvisionalDocumentId | int | Yes | FK | exm.IssuedDocument.Id | the provisional certificate |
| ConfermentRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type CONF: the decision of the Syndicate |
| AlumniStatusId | int | Yes | FK | stu.StudentStatusHistory.Id | the row that set Alumni |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for a student who was Graduated but not conferred at go-live |

Indexes: `UX_Graduation_StudentId` (unique, where `RemovedAt IS NULL`), `IX_Graduation_StudentId`, `IX_Graduation_GraduationListId`, `IX_Graduation_ImportBatchId`, `IX_Graduation_SemesterResultId`, `IX_Graduation_ClearanceRequestId`,
`IX_Graduation_ConfermentRecordId`, `UX_Graduation_GraduatedStatusId`, `UX_Graduation_ProvisionalDocumentId` and `UX_Graduation_AlumniStatusId` (each unique, where not null).
Check constraints: `CK_Graduation_Cgpa`: `BETWEEN 0 AND 4`; `CK_Graduation_Source`: `ImportBatchId` is set, or `GraduationListId`, `SemesterResultId` and
`ClearanceRequestId` are all set; `CK_Graduation_Removed`: `RemovedAt` and `RemovalReason` are both null or both set;
`CK_Graduation_Conferred`: `ConfermentRecordId` and `AlumniStatusId` are both null or both set, and set only when `GraduatedStatusId` is.
Seed data: none.

- The approval of the list sets Graduated for everyone on it, in one transaction. The provisional certificates and transcripts follow within 5 working days of the final result (`exm.ResultSheet.PublishedAt`); the page of the
  Controller shows the days left.
- **Merit positions** (BR-26) are computed from these rows and not stored: the graduates of a batch by CGPA, then by total marks, without those who were readmitted. A list of the same batch that is approved later may therefore move
  somebody down, so the merit list says from which date it is (open point 8).
- **A wrong conferment** is taken back in the status history. `ConfermentRecordId` and `AlumniStatusId` are then cleared for the right conferment, the audit log and the status history keep the first one, and the original certificate is revoked.
- A graduation that was wrong is taken back in the status history (STU1), its documents are revoked, and this row gets `RemovedAt` with the reason. It keeps all its other values, and the student can graduate again later with a
  new row (open point 6).

#### sec.ApprovalType (one new seed row)

MEDC Medical case.

#### sec.Permission and sec.RolePermission (new seed rows)

| Permission | Allowed roles |
|---|---|
| STU.MedicalCase.Enter | DepartmentCoordinator |
| STU.MedicalCase.Approve | DepartmentChairman |
| STU.Promotion.Confirm | Registrar |
| STU.Readmission.Request | DepartmentCoordinator |
| STU.Readmission.Approve | Registrar |
| STU.Lifecycle.View (the lists, watch lists and reports) | Registrar, ControllerOfExaminations, DepartmentChairman, DepartmentCoordinator |
| STU.Lifecycle.Export (export) | Registrar, DepartmentChairman |
| STU.Cancellation.Decide | Registrar |
| STU.Withdrawal.Record | Registrar |
| STU.Clearance.Decide | ClearanceOfficer |
| STU.ClearanceList.Manage | Registrar |
| STU.Card.Manage | Registrar |
| STU.Graduation.Approve | ControllerOfExaminations |
| STU.Conferment.Record | Registrar |

- A department role acts only on the students whose current batch is in its department (SR-04). A Clearance Officer sees only the items of the office or department in which they work (`fac.Staff`, or `fac.Faculty` for a
  teacher who holds the role), with the name, ID and
  batch of the student.
- Whoever changes a status in one of these steps also needs `STU.Status.Change`, and BR-44 names the office: the Controller for Graduated and the Registrar for the others. The conferment sets Alumni, so the Registrar records it
  (open point 5).
- `STU.Readmission.Approve` also covers the return from a suspension, and `STU.Promotion.Confirm` and `STU.Cancellation.Decide` make the readmission that follows from them.
- Certificates and transcripts are issued with `EXM.Document.Issue` (EXM1). A student sees and makes their own requests without a permission.

### Audit log of STU2

Changes to the 13 tables go to the audit log, with the old and new values. The values of `MedicalCase.CertificateDocumentId` and of the reason of a medical case are shown only to those who may see personal data (NFR-PRV-01).

### Relationships of STU2

The `CreatedBy` and `UpdatedBy` links to `UserAccount` and the links to `fin.Due` are left out.

```mermaid
erDiagram
    Student ||--o{ MedicalCase : submits
    Student ||--o{ PromotionCheck : "checked in"
    SemesterResult ||--o| PromotionCheck : "decides"
    Student ||--o{ Readmission : repeats
    PromotionCheck |o--o{ Readmission : causes
    MedicalCase |o--o{ Readmission : causes
    StudentStatusHistory |o--o| Readmission : "awaits in"
    StudentPlacement |o--o| Readmission : "placed by"
    Student ||--o{ CancellationCase : "decided in"
    Readmission |o--o| CancellationCase : "chosen in"
    StudentStatusHistory |o--o| CancellationCase : "cancelled in"

    ClearanceList ||--o{ ClearanceListEntry : names
    Office |o--o{ ClearanceListEntry : "answers for"
    Student ||--o{ ClearanceRequest : "cleared in"
    ClearanceList ||--o{ ClearanceRequest : "used by"
    ClearanceRequest ||--o{ ClearanceItem : asks
    ClearanceListEntry ||--o{ ClearanceItem : answers
    Student ||--o{ Withdrawal : "applies for"
    ClearanceRequest ||--o| Withdrawal : clears
    StudentStatusHistory |o--o| Withdrawal : "ends in"

    Student ||--o{ DocumentRequest : requests
    IssuedDocument |o--o| DocumentRequest : answers
    StudentIdCard |o--o| DocumentRequest : answers
    Student ||--o{ StudentIdCard : carries
    Program ||--o{ GraduationList : graduates
    GraduationList ||--o{ Graduation : lists
    Student ||--o{ Graduation : reaches
    SemesterResult ||--o{ Graduation : proves
    ClearanceRequest ||--o{ Graduation : clears
    ApprovalRecord |o--o{ Graduation : confers
    ApprovalRecord |o--o{ Readmission : approves
    ApprovalRecord |o--o{ GraduationList : approves
    ApprovalRecord |o--o{ MedicalCase : approves
```

### Coverage of STU2

| Requirement | Served by |
|---|---|
| FR-STU-07, BR-24, UR-13 | Readmission, also with the application of the student; the Cancelled versions of the results (EXM1), the registrations (ACA2) and dues (FIN1) |
| FR-STU-08, BR-23 | PromotionCheck; Readmission with the cause PromotionFailed |
| FR-STU-09 | the lists are computed from ACA2, FIN1 and EXM1; MedicalCase |
| FR-STU-10 | Readmission.PlacementId; the placement of STU1 with the cause Readmission |
| FR-STU-11 | the status history of STU1; Readmission with the cause SuspensionReturn |
| FR-STU-12 | Withdrawal, ClearanceRequest |
| FR-STU-13 | the list is computed; CancellationCase keeps the decision |
| FR-STU-14, BR-02 | computed from the admission batch and `ACA.MaximumDurationYears`; the event SevenYearLimitWarning, with one message per student and month |
| FR-STU-18 | DocumentRequest with the due and what was issued |
| FR-STU-19, BR-38 | ClearanceList, ClearanceListEntry, ClearanceRequest, ClearanceItem |
| FR-STU-20, BR-25 | GraduationList, Graduation; the candidates and what they still miss are computed |
| FR-STU-21 | Graduation.ConfermentRecordId and AlumniStatusId |
| FR-STU-22 | StudentIdCard |
| BR-26, FR-EXM-27 | computed from Graduation.Cgpa and TotalMarks |
| BR-41, BR-43, BR-44 | the approval columns, `..._NotOwnApproval`, the rows of the status history |
| Section 11.1 | readmission, withdrawal, clearance request, clearance item, document request and graduation record are here; a suspension is a row of the status history (STU1) |
| Section 12.1 reports | readmissions, withdrawals and cancellations: their tables; promotion failures: PromotionCheck; 7-year list: computed; clearance status and graduation list: ClearanceItem, Graduation |

### Open points of STU2 for the product owner

Approving STU2 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Who approves a medical case** (Q-63). BR-24 speaks of an "approved medical case" and names nobody. Proposed: the Coordinator enters the certificate and the Department Chairman decides, as for an excused absence (FR-ACA-13).
2. **Which readmissions count toward the limit of two** (Q-64). Proposed: all of them, also after a medical case or a suspension, because BR-24 makes no exception.
3. **Who issues a testimonial.** FR-STU-18 lets students ask for one, but no requirement says who writes it. Proposed: the Controller's office issues it with a number and QR code, like the other documents.
4. **ID cards** are not assigned to an office. Proposed: the Registrar's office prints and hands them out.
5. **Who records the conferment** (Q-65). BR-44 gives only Graduated to the Controller, so Alumni belongs to the Registrar. Proposed: the Registrar records the decision of the Syndicate.
6. **A graduation that was wrong.** Proposed: a wrong Graduated status is taken back in the status history, the documents are revoked, and the graduation record gets a removal date with the reason.
7. **Refusing a withdrawal.** FR-STU-12 does not say whether the Registrar may refuse. Proposed: only for a formal reason, such as an application that somebody else sent.
8. **Merit positions when some students finish later** (Q-69). BR-26 ranks the graduates of a batch, but some complete their clearance or a special examination later. Proposed: everyone of the batch who graduates without a readmission
   is ranked, and the list is computed with its date, so a later graduate may move others down.
9. **Applying for readmission.** UR-13 lets the student apply, and FR-STU-07 lets the Coordinator record the request. Proposed: both. The student may apply in the portal, and the Coordinator checks the application and turns it into the request.
10. **The end of the 7 years during a readmission** (Q-70). Proposed: the system warns the Registrar but does not refuse, and the studentship is cancelled only when the limit is reached (BR-44).
