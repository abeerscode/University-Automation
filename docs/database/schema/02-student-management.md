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
