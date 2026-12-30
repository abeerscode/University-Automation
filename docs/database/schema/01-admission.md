# Schema: Admission (ADM1)

- Status: Draft, waiting for approval in `../approvals.md`
- Requirements covered: FR-ADM-01 to FR-ADM-20; BR-03, BR-04, BR-27, BR-28, BR-37, BR-41 to BR-43; the "Eligibility rules and admission units" of Section 13; SR-06, SR-12, SR-18;
  NFR-PRV-02 to NFR-PRV-04; UR-03 to UR-06, UR-33, UR-34; the admission reports of Section 12.1; the applicant part of FR-SEC-04, FR-FIN-09, FR-WEB-04 and FR-WEB-05
- Depends on approved keys: SEC1, ACA1, STU1
- **Needs before its migration:** ACA2 (the first registrations) and FIN1 (`fin.Due`, `fin.LedgerAccount`, `fin.FeeRate`)
- Size: 23 new tables in `adm`, new seed rows (the template circular, subjects, examination boards, grade conversions, 10 permissions). Two existing tables change: `fin.LedgerAccount` and
  `fin.FeeRate` get one column each

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as defined in `07-administration-security.md`. Every table below is
  audited, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`. Nothing is deleted (BR-42), with one exception, the same as in ACA1: the lines of a circular (`AdmissionUnit`, `UnitDepartment`, `QuotaCategory`, `QuotaSeat`, `AllocationRound` and the three rule tables) may be removed while it is a Draft, because a draft
  is no history yet. A quota that was copied from last year and is not wanted can therefore be taken out. The interceptor of ACA1 (`IDraftLine`) also checks the status of the circular.
- "The Facade" is the business layer: it checks what one row cannot show.
- **Email and mobile** are those of the applicant's account (SEC1) and are not repeated.
- **Two people at once (SR-12).** A step on one application writes `adm.Application`; an allocation round, a closure and a change of the circular write `adm.Circular`. Their `RowVersion` finds the second person.

## How the tables follow the work

1. **The circular** of an intake holds units, departments, seats, quotas, rules and dates. A new one starts as a copy of the last one, and the first as a copy of the seeded template with the defaults of
   Section 5.1. From the publication on, the rules, units and seats are fixed; only dates can move, and never for a step that has begun.
2. **The applicant** fills in the personal data and examinations once per intake, and then makes one application per unit.
3. **Submitting** checks the rules of every department of the unit. Because rules and data are both fixed from then on, the result can be computed again at any time and is not stored per rule.
4. **The application fee** makes the application Complete, with a test roll. The admit card is printed from the row.
5. **Marks** are imported, the merit list is made per unit, and the committee publishes it with the last selected position.
6. **Allocation** runs in rounds. An allocation row never changes its department: a move to a higher choice is a new row that names the old one.
7. **The closure** makes the students of one department in one transaction (SR-06).

## Tables: the circular

### adm.Circular

Purpose: the admission of one intake, with its dates. Requirements: FR-ADM-01, FR-WEB-04, BR-28, FR-ADM-18. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Status | nvarchar(30) | No | IX | | Template (one row, only copied), Draft, Published, Closed |
| AdmissionYear | smallint | Yes | | | null only for the template |
| IntakeNo | tinyint | No | | | default 1 (BR-04) |
| Title | nvarchar(200) | No | | | |
| Introduction | nvarchar(max) | Yes | | | plain text for the website, Bangla or English |
| ApplicationOpensAt | datetimeoffset(0) | Yes | | | this and every date below is required to publish |
| ApplicationClosesAt | datetimeoffset(0) | Yes | | | |
| ApplicationFeeDeadline | date | Yes | | | the last day to pay the application fee; may be after the window, so that an applicant whose equivalence is approved late can still pay (open point 11) |
| ResultOn | date | Yes | | | |
| ChoiceOpensAt | datetimeoffset(0) | Yes | | | |
| ChoiceClosesAt | datetimeoffset(0) | Yes | | | |
| VerificationFrom | date | Yes | | | days on which original documents are checked |
| VerificationTo | date | Yes | | | |
| ClosureOn | date | Yes | | | no allocation after this day (BR-28) |
| RefundsAllowed | bit | No | | | default 0: whether an applicant who cancels gets the admission fee back (FR-ADM-18) |
| RefundTerms | nvarchar(500) | Yes | | | required when `RefundsAllowed` |
| PublishedAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_Circular_AdmissionYear_IntakeNo` (unique, where `AdmissionYear IS NOT NULL`), `UX_Circular_Template` (unique on Status, where `Status = 'Template'`), `IX_Circular_Status`.
Check constraints: `CK_Circular_Status`; `CK_Circular_Year`: `(Status = 'Template' AND AdmissionYear IS NULL) OR (Status <> 'Template' AND AdmissionYear IS NOT NULL AND AdmissionYear BETWEEN 2000 AND 2099)`;
`CK_Circular_Published`: for Published and Closed, `PublishedAt` and all nine dates are set, otherwise `PublishedAt` is null; `CK_Circular_Order`: each closing date is not before its opening date;
`CK_Circular_Refund`: `RefundsAllowed = 0 OR RefundTerms IS NOT NULL`.
Seed data: the template.

The Facade checks the order of all dates with the tests and rounds before publishing. A date that moves after the publication is in the audit log, and the website shows the new one at once.

### adm.AdmissionUnit

Purpose: a unit of a circular with its test. Requirements: FR-ADM-01, FR-ADM-08, FR-ADM-11, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CircularId | int | No | FK | adm.Circular.Id | |
| Code | nvarchar(5) | No | | | A, B, C |
| Name | nvarchar(100) | No | | | for example "Science group" |
| TestAt | datetimeoffset(0) | Yes | | | required to publish |
| TestVenue | nvarchar(300) | Yes | | | the same |
| TestMaximumMarks | decimal(5,2) | Yes | | | the same; the import refuses a higher mark |
| PassMarks | decimal(5,2) | Yes | | | the lowest mark for the merit list; null: every applicant who was present (open point 1) |
| SelectedUpTo | int | Yes | | | the last merit position that is selected and may rank departments; set with the publication, and may grow while seats are vacant. An applicant with an accepted quota claim and a merit position is selected too, whatever the position |
| ResultPublishedAt | datetimeoffset(0) | Yes | | | |

Indexes: `UX_AdmissionUnit_CircularId_Code` (unique), `UX_AdmissionUnit_Id_CircularId` (unique constraint; the tables below refer to it).
Check constraints: `CK_AdmissionUnit_Marks`: `TestMaximumMarks IS NULL OR (TestMaximumMarks > 0 AND (PassMarks IS NULL OR PassMarks BETWEEN 0 AND TestMaximumMarks))`; `CK_AdmissionUnit_Published`: `ResultPublishedAt IS NULL OR
SelectedUpTo IS NOT NULL`; `CK_AdmissionUnit_SelectedUpTo`: null or `>= 0`.
Seed data: in the template, Unit A (science group), Unit B (any group) and Unit C (any group).

### adm.UnitDepartment

Purpose: a department in a unit, with its seats. Requirements: FR-ADM-01, BR-03, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| AdmissionUnitId | int | No | FK | adm.AdmissionUnit | composite key with CircularId |
| CircularId | int | No | FK | adm.AdmissionUnit | Denormalized: needed for the unique index "one unit per department" |
| DepartmentId | int | No | FK | aca.Department.Id | |
| Seats | smallint | No | | | all seats, with the quota seats among them; from `ADM.SeatsPerIntake`, and equal to `Batch.Seats` |

Indexes: `UX_UnitDepartment_CircularId_DepartmentId` (unique): a department takes part in one unit, because its rolls follow one merit list (BR-04); `UX_UnitDepartment_Id_AdmissionUnitId` (unique constraint),
`IX_UnitDepartment_AdmissionUnitId_CircularId`, `IX_UnitDepartment_DepartmentId`.
Check constraints: `CK_UnitDepartment_Seats`: `BETWEEN 1 AND 999`.
Seed data: in the template, CSE and CIVIL in Unit A, BBA in Unit B, ENG in Unit C, each 120.

Publishing the circular makes the batches of the intake where they do not exist yet (ACA1), in the same transaction. From then on `ADM.SeatsPerIntake` and `ACA.SectionSize` can no longer change for this intake, so the seats, the rolls and the sections always fit together.

### adm.QuotaCategory

Purpose: a quota that the circular declares. Requirements: FR-ADM-01, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CircularId | int | No | FK | adm.Circular.Id | |
| Name | nvarchar(100) | No | | | |
| RequiredDocument | nvarchar(200) | No | | | what the applicant must upload and show |

Indexes: `UX_QuotaCategory_CircularId_Name` (unique).
Check constraints: none.
Seed data: none: there is no quota unless the circular declares one.

### adm.QuotaSeat

Purpose: the seats of a quota in a department. Requirements: FR-ADM-01, FR-ADM-13, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| QuotaCategoryId | int | No | FK | adm.QuotaCategory.Id | of the same circular; the Facade checks this |
| UnitDepartmentId | int | No | FK | adm.UnitDepartment.Id | |
| Seats | smallint | No | | | together at most the seats of the department |

Indexes: `UX_QuotaSeat_QuotaCategoryId_UnitDepartmentId` (unique), `IX_QuotaSeat_UnitDepartmentId`.
Check constraints: `CK_QuotaSeat_Seats`: `>= 1`.
Seed data: none.

### adm.AllocationRound

Purpose: one round of the allocation. Requirements: FR-ADM-01, FR-ADM-13, FR-ADM-14. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| CircularId | int | No | FK | adm.Circular.Id | |
| RoundNo | tinyint | No | | | 1, 2, 3 ... |
| RunsOn | date | No | | | |
| FeeDeadline | date | No | | | the last day to pay the admission fee for a seat of this round |
| ChoiceOpensAt | datetimeoffset(0) | Yes | | | an extra choice window before this round, for applicants who were selected later; null for a round without one |
| ChoiceClosesAt | datetimeoffset(0) | Yes | | | |
| RunAt | datetimeoffset(0) | Yes | | | |
| PublishedAt | datetimeoffset(0) | Yes | | | the applicants see the round from here |

Indexes: `UX_AllocationRound_CircularId_RoundNo` (unique).
Check constraints: `CK_AllocationRound_RoundNo`: `>= 1`; `CK_AllocationRound_Deadline`: `FeeDeadline >= RunsOn`; `CK_AllocationRound_Choice`: both choice times are null, or both are set and in order; `CK_AllocationRound_Published`: `PublishedAt IS NULL OR RunAt IS NOT NULL`.
Seed data: none.

The rounds of all units run together. More rounds can be added until the closure.

## Tables: eligibility

### adm.EligibilityRule

Purpose: what a department asks of its applicants. Requirements: FR-ADM-01, FR-ADM-04, BR-27, Section 13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UnitDepartmentId | int | No | UX | adm.UnitDepartment.Id | |
| MinimumCombinedGpa | decimal(4,2) | No | | | SSC and HSC together, up to 10.00 |
| MinimumExamGpa | decimal(3,2) | No | | | in each of the two |
| SscYearFrom | smallint | Yes | | | accepted passing years; required to publish |
| SscYearTo | smallint | Yes | | | |
| HscYearFrom | smallint | Yes | | | |
| HscYearTo | smallint | Yes | | | |
| AcceptsAnyGroup | bit | No | | | 0: only the groups of `adm.EligibilityRuleGroup` |
| AcceptsDiploma | bit | No | | | default 0 (BR-27) |

Indexes: `UX_EligibilityRule_UnitDepartmentId`.
Check constraints: `CK_EligibilityRule_Gpa`: `MinimumCombinedGpa BETWEEN 0 AND 10 AND MinimumExamGpa BETWEEN 0 AND 5`; `CK_EligibilityRule_Years`: each pair is null, or both are set and in order.
Seed data: in the template, the four rows of the Section 5.1 table.

The rules that BR-27 fixes for everyone stay in the Facade: Bangladeshi citizens, at least 5 O Level subjects with Mathematics and 2 A Level subjects, the best 5 and best 2 grades.

### adm.EligibilityRuleGroup

Purpose: an accepted HSC group. Requirements: FR-ADM-04, BR-27. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| EligibilityRuleId | int | No | FK | adm.EligibilityRule.Id | |
| GroupName | nvarchar(30) | No | | | Science, Humanities, BusinessStudies, Other |

Indexes: `UX_EligibilityRuleGroup_EligibilityRuleId_GroupName` (unique).
Check constraints: `CK_EligibilityRuleGroup_GroupName`.
Seed data: in the template, Science for CSE and CIVIL.

### adm.EligibilityRuleSubject

Purpose: a minimum grade in a subject. Requirements: FR-ADM-04, BR-27. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| EligibilityRuleId | int | No | FK | adm.EligibilityRule.Id | |
| ExamLevel | nvarchar(30) | No | | | SSC, HSC |
| SubjectId | int | No | FK | adm.Subject.Id | |
| MinimumGradePoint | decimal(3,2) | No | | | |

Indexes: `UX_EligibilityRuleSubject_EligibilityRuleId_ExamLevel_SubjectId` (unique), `IX_EligibilityRuleSubject_SubjectId`.
Check constraints: `CK_EligibilityRuleSubject_ExamLevel`; `CK_EligibilityRuleSubject_Point`: `BETWEEN 0 AND 5`.
Seed data: in the template, HSC Physics, Chemistry and Higher Mathematics 3.50 for CSE and CIVIL, and HSC English 3.50 for ENG.

### adm.Subject

Purpose: the school subjects, so that a rule and a certificate mean the same one. Requirements: FR-ADM-04, FR-ADM-05, BR-27. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Name | nvarchar(100) | No | UX | | |
| IsActive | bit | No | | | default 1 |

Indexes: `UX_Subject_Name`.
Check constraints: none.
Seed data: Bangla, English, Mathematics, Higher Mathematics, Physics, Chemistry, Biology, ICT, Accounting, Finance and Banking, Business Organisation and Management, Economics, Geography, History, Civics, Logic, Statistics,
General Science, Religious Studies, Agriculture Studies (20 rows).

### adm.ExamBoard

Purpose: the examination boards, so that one certificate is always written the same way. Requirements: FR-ADM-03, FR-ADM-06. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Name | nvarchar(100) | No | UX | | |
| IsBangladeshi | bit | No | | | 1: roll and registration number are required |
| IsActive | bit | No | | | default 1 |

Indexes: `UX_ExamBoard_Name`.
Check constraints: none.
Seed data (14 rows): Dhaka, Rajshahi, Cumilla, Jashore, Chattogram, Barishal, Sylhet, Dinajpur, Mymensingh, Madrasah, Technical; Cambridge International, Pearson Edexcel, Other.

### adm.GradeConversion

Purpose: the grade point of a letter grade. Requirements: FR-ADM-05, BR-27. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Scale | nvarchar(30) | No | | | Board (SSC, HSC and equal), Cambridge (O and A Level) |
| FromAdmissionYear | smallint | No | | | the first intake it holds for; a change never touches a published circular |
| LetterGrade | nvarchar(5) | No | | | |
| GradePoint | decimal(3,2) | Yes | | | null: this grade in a counted subject makes the applicant ineligible |

Indexes: `UX_GradeConversion_Scale_FromAdmissionYear_LetterGrade` (unique).
Check constraints: `CK_GradeConversion_Scale`; `CK_GradeConversion_Point`: null or `BETWEEN 0 AND 5`; `CK_GradeConversion_Year`: `BETWEEN 2000 AND 2099`.
Seed data, from 2000: Cambridge A* 5.00, A 4.00, B 3.50, C 3.00, and D, E, F, G, U without a point (BR-27); Board A+ 5.00, A 4.00, A- 3.50, B 3.00, C 2.00, D 1.00, F 0.00 (the national scale; open point 7).

The grades 9 to 1 of some O Level boards are turned into letters by the committee with the equivalence (open point 16). A foreign result is converted by the committee.

## Tables: the applicant

### adm.Applicant

Purpose: a person in one intake, with the personal data of Section 11.2. Requirements: FR-ADM-02, FR-ADM-03, FR-ADM-09, NFR-PRV-02 to NFR-PRV-04, SR-06. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicantNo | nvarchar(10) | No | UX | | the applicant ID: admission year (2 digits) and a number of 6 digits, for example 27000123 (open point 6) |
| UserAccountId | int | No | FK | sec.UserAccount.Id | |
| CircularId | int | No | FK | adm.Circular.Id | |
| NameEnglish, NameBangla, FatherName, MotherName | nvarchar(200) | Yes | | | four columns. The form is saved step by step, so everything here may be empty until the first application is submitted (UI-55) |
| DateOfBirth | date | Yes | | | |
| Gender | nvarchar(30) | Yes | | | Male, Female, Other |
| Nationality | nvarchar(50) | Yes | | | |
| BloodGroup | nvarchar(3) | Yes | | | optional |
| IdentityNumberType | nvarchar(30) | Yes | | | NationalId, BirthRegistration |
| IdentityNumberCiphertext | varbinary(64) | Yes | | | encrypted as in `stu.Student`, with the associated data `adm.Applicant:{ApplicantNo}` (NFR-PRV-02) |
| PresentAddress, PermanentAddress | nvarchar(500) | Yes | | | two columns |
| GuardianName | nvarchar(200) | Yes | | | |
| GuardianRelation | nvarchar(50) | Yes | | | |
| GuardianMobile | nvarchar(20) | Yes | | | |
| PhotoDocumentId, SignatureDocumentId | int | Yes | FK | sec.UploadedDocument.Id | two columns |
| DataUseAcceptedAt | datetimeoffset(0) | Yes | | | the data-use notice (NFR-PRV-04) |
| CompletedAt | datetimeoffset(0) | Yes | | | set with the first submitted application; from then on the data is fixed, and the committee corrects a mistake with a reason |
| PersonKey | varbinary(32) | Yes | | | SHA-256 of board, roll and year of both examinations, set with `CompletedAt`; the roll is first written without spaces and with English digits. Denormalized: lets the database refuse the same person with a second account (FR-ADM-06, open point 12) |
| StudentId | char(8) | Yes | FK | stu.Student.StudentId | set at the closure |
| AnonymisedAt | datetimeoffset(0) | Yes | | | 2 years after the intake for those not admitted (NFR-PRV-03) |

Indexes: `UX_Applicant_ApplicantNo`, `UX_Applicant_UserAccountId_CircularId` (unique), `UX_Applicant_StudentId` (unique, where not null), `UX_Applicant_CircularId_PersonKey` (unique, where `PersonKey IS NOT NULL`), `IX_Applicant_CircularId`, `IX_Applicant_NameEnglish`, `IX_Applicant_PhotoDocumentId`, `IX_Applicant_SignatureDocumentId`.
Check constraints: `CK_Applicant_Gender`, `CK_Applicant_BloodGroup`, `CK_Applicant_IdentityNumberType`: null or the values of `stu.Student`; `CK_Applicant_IdentityNumber`: type and number are both null or both set; `CK_Applicant_Complete`: `CompletedAt IS NULL OR AnonymisedAt IS NOT NULL
OR` everything except BloodGroup is set; `CK_Applicant_Anonymised`: `AnonymisedAt IS NULL OR StudentId IS NULL`.
Seed data: none.

- **Anonymising** (2 years after the intake, for those not admitted) clears the personal columns here, `PersonKey`, the board, roll, registration number and year of the examinations and the document files, and writes "Anonymised" as the payer of the receipts (FIN1). It keeps gender,
  group, GPA, subject grades, unit, marks and allocations for the annual statistics. The account is anonymised by the rule of SEC1 only when the same person has no later application, is no student and holds no other role.
- **One account, one student.** An account that belongs to a student cannot apply again, because a student has one account. Such a person registers with another mobile number or email. The page says so before anything is filled in.
- **The same person twice.** A second account with the same two examinations is refused with its first submission, for every unit of the intake. When somebody used another person's certificate, the committee clears the key of the wrong applicant with a reason (`ADM.Applicant.Correct`).
- The result search of the website uses `ApplicantNo` and `DateOfBirth` (FR-WEB-05).

### adm.ApplicantExam

Purpose: the SSC and HSC results, or their equals. Requirements: FR-ADM-03 to FR-ADM-06, BR-27, Section 11.2. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicantId | int | No | FK | adm.Applicant.Id | |
| ExamLevel | nvarchar(30) | No | | | SSC, HSC: the level it counts as |
| ExamName | nvarchar(30) | No | | | SSC, Dakhil, OLevel, HSC, Alim, Diploma, ALevel, Foreign, as in `stu.StudentPriorExam` |
| ExamBoardId | int | Yes | FK | adm.ExamBoard.Id | |
| OtherBoard | nvarchar(150) | Yes | | | the name, when the board is Other |
| RollNo | nvarchar(30) | Yes | | | the candidate number for O and A Level |
| RegistrationNo | nvarchar(30) | Yes | | | required for a Bangladeshi board; the Facade checks this |
| PassingYear | smallint | Yes | | | |
| GroupName | nvarchar(30) | Yes | | | Science, Humanities, BusinessStudies, Other; none for O and A Level |
| Gpa | decimal(3,2) | Yes | | | null until an equivalence is approved, for O and A Level, Diploma and foreign results. Denormalized then: repeats `Equivalence.ApprovedGpa`, because the rules, the merit ties and the copy to the student read one column |

Indexes: `UX_ApplicantExam_ApplicantId_ExamLevel` (unique), `IX_ApplicantExam_ExamBoardId`.
Check constraints: `CK_ApplicantExam_ExamLevel`, `CK_ApplicantExam_ExamName`, `CK_ApplicantExam_PassingYear`: as in `stu.StudentPriorExam`; `CK_ApplicantExam_GroupName`; `CK_ApplicantExam_Gpa`: null or `BETWEEN 0 AND 5`.
Seed data: none.

The board, roll and year may be null while the form is filled in and after the anonymising. The Facade requires them to submit.

### adm.ApplicantExamSubject

Purpose: the grade of a subject. Requirements: FR-ADM-03, FR-ADM-05, Section 11.2. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicantExamId | int | No | FK | adm.ApplicantExam.Id | |
| SubjectName | nvarchar(100) | No | | | as on the certificate |
| SubjectId | int | Yes | FK | adm.Subject.Id | the subject of the list that it is; null when it is none of them |
| LetterGrade | nvarchar(5) | No | | | the point follows from `adm.GradeConversion` |
| IsActive | bit | No | | | default 1; off for a line taken out |

Indexes: `UX_ApplicantExamSubject_ApplicantExamId_SubjectName` (unique), `IX_ApplicantExamSubject_SubjectId`.
Check constraints: none.
Seed data: none.

### adm.ApplicantDocument

Purpose: optional certificate scans, and the grade sheets of an equivalence. Requirements: FR-ADM-03, FR-ADM-05, SR-20. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicantId | int | No | FK | adm.Applicant.Id | |
| UploadedDocumentId | int | No | UX | sec.UploadedDocument.Id | category CertificateScan |
| Title | nvarchar(200) | No | | | |
| IsActive | bit | No | | | default 1 |

Indexes: `UX_ApplicantDocument_UploadedDocumentId`, `IX_ApplicantDocument_ApplicantId`.
Check constraints: none.
Seed data: none.

### adm.Equivalence

Purpose: the decision of the committee on an O or A Level, Diploma or foreign result. Requirements: FR-ADM-05, BR-27, BR-41, BR-43. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicantExamId | int | No | FK | adm.ApplicantExam.Id | |
| Status | nvarchar(30) | No | IX | | Requested, Approved, Refused, Superseded (a wrong decision that a newer row corrects) |
| ComputedGpa | decimal(3,2) | Yes | | | what the conversion table gives; null for a foreign result. Denormalized: what the committee saw |
| ApprovedGpa | decimal(3,2) | Yes | | | also written to `ApplicantExam.Gpa` |
| ApprovedGroup | nvarchar(30) | Yes | | | the group it counts as, for the rules that ask for one |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type ADEQ; one record may cover many applicants. Required when Approved, allowed when Refused |
| SupersedesId | int | Yes | FK | adm.Equivalence.Id | the wrong decision that this one corrects (BR-41) |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |

Indexes: `UX_Equivalence_ApplicantExamId_Open` (unique on ApplicantExamId, where `Status IN ('Requested', 'Approved')`), `IX_Equivalence_ApplicantExamId`, `UX_Equivalence_SupersedesId` (unique, where not null), `IX_Equivalence_Status`, `IX_Equivalence_ApprovalRecordId`, `IX_Equivalence_DecidedBy`.
Check constraints: `CK_Equivalence_Status`; `CK_Equivalence_Decided`: `DecidedBy` and `DecidedAt` are both null for Requested and both set otherwise; `CK_Equivalence_Approved`: `(Status <> 'Approved' OR (ApprovedGpa IS NOT NULL AND ApprovalRecordId IS NOT NULL)) AND (Status NOT IN ('Requested', 'Refused') OR ApprovedGpa IS NULL) AND (Status <> 'Requested' OR ApprovalRecordId IS NULL)`;
`CK_Equivalence_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`; `CK_Equivalence_Gpa`: each GPA is null or `BETWEEN 0 AND 5`; `CK_Equivalence_Group`: null or one of the four groups.
Seed data: none.

A decision can be corrected only until the result of the unit is published, because it can change the eligibility and the ties.

## Tables: applications

### adm.Application

Purpose: the application of a person to one unit. Requirements: FR-ADM-03, FR-ADM-04, FR-ADM-06 to FR-ADM-09, FR-ADM-13 to FR-ADM-15, FR-ADM-18, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicantId | int | No | FK | adm.Applicant.Id | |
| AdmissionUnitId | int | No | FK | adm.AdmissionUnit.Id | of the applicant's circular; the Facade checks this |
| Status | nvarchar(30) | No | IX | | Draft, Submitted, Ineligible, Complete, Cancelled |
| SubmittedAt | datetimeoffset(0) | Yes | | | the last tie-breaker of BR-28 |
| FeeDueId | int | Yes | FK | fin.Due.Id | the application fee |
| CompletedAt | datetimeoffset(0) | Yes | | | when the fee was paid |
| TestRoll | int | Yes | | | given with `CompletedAt`; on the admit card |
| MigrationStoppedAt | datetimeoffset(0) | Yes | | | the applicant keeps the present seat |
| DocumentsVerifiedAt | datetimeoffset(0) | Yes | | | the originals were seen (FR-ADM-14) |
| DocumentsVerifiedBy | int | Yes | FK | sec.UserAccount.Id | |
| AdmissionFeeDueId | int | Yes | FK | fin.Due.Id | the admission fee; one per application, also after a move (open point 4) |
| SelectionEndedAt | datetimeoffset(0) | Yes | | | out of all later rounds: the seat lapsed unpaid, the applicant cancelled the admission, or confirmed in another unit (FR-ADM-14, FR-ADM-15, FR-ADM-18). Every round reads it |
| SelectionEndReason | nvarchar(500) | Yes | | | |
| CancelledAt | datetimeoffset(0) | Yes | | | the application itself was withdrawn before the result |
| CancellationReason | nvarchar(500) | Yes | | | |

Indexes: `UX_Application_ApplicantId_AdmissionUnitId` (unique, where `Status <> 'Cancelled'`), `UX_Application_AdmissionUnitId_TestRoll` (unique, where `TestRoll IS NOT NULL`),
`UX_Application_Id_AdmissionUnitId` (unique constraint), `UX_Application_FeeDueId`, `UX_Application_AdmissionFeeDueId` (each unique, where not null), `IX_Application_ApplicantId`, `IX_Application_AdmissionUnitId_Status`, `IX_Application_DocumentsVerifiedBy`.
Check constraints: `CK_Application_Status`; `CK_Application_Submitted`: `Status IN ('Draft', 'Cancelled') OR SubmittedAt IS NOT NULL`; `CK_Application_SelectionEnded`: `SelectionEndedAt` and `SelectionEndReason` are both null or both set; `CK_Application_Complete`: `Status <> 'Complete' OR (CompletedAt IS NOT NULL AND TestRoll IS NOT NULL)`; `CK_Application_Verified`:
`DocumentsVerifiedAt` and `DocumentsVerifiedBy` are both null or both set; `CK_Application_Cancelled`: `CancelledAt` and `CancellationReason` are both set when the status is Cancelled, and both null otherwise.
Seed data: none.

- **What the applicant sees** (FR-ADM-09) is worked out: submitted, paid (Complete), admit card ready (Complete, with a test date), result published (the unit), selected (the position), allocated, admission confirmed and admitted (`adm.Allocation`), cancelled.
- **Ineligible** means that no department's rules are met; the applicant sees every rule that failed and cannot pay. When the committee approves an equivalence afterwards, the check runs again.
- With an examination that still needs its equivalence, the application is Submitted and the due is made only after the approval.
- An application that is unpaid after `ApplicationFeeDeadline` is not Complete: it gets no test roll, and its due is cancelled.

### adm.ApplicationQuota

Purpose: a quota that the applicant claims. Requirements: FR-ADM-13, FR-ADM-14, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicationId | int | No | FK | adm.Application.Id | |
| QuotaCategoryId | int | No | FK | adm.QuotaCategory.Id | |
| DocumentId | int | No | FK | sec.UploadedDocument.Id | category CertificateScan |
| Status | nvarchar(30) | No | | | Claimed, Accepted, Refused |
| DecidedBy | int | Yes | FK | sec.UserAccount.Id | |
| DecidedAt | datetimeoffset(0) | Yes | | | |
| DecisionReason | nvarchar(500) | Yes | | | required when Refused |

Indexes: `UX_ApplicationQuota_ApplicationId_QuotaCategoryId` (unique), `IX_ApplicationQuota_QuotaCategoryId_Status`, `IX_ApplicationQuota_DocumentId`, `IX_ApplicationQuota_DecidedBy`.
Check constraints: `CK_ApplicationQuota_Status`; `CK_ApplicationQuota_Decided`: `DecidedBy` and `DecidedAt` are both null for Claimed and both set otherwise; `CK_ApplicationQuota_Refused`: `Status <> 'Refused' OR DecisionReason IS NOT NULL`.
Seed data: none.

Only an accepted claim takes part in the allocation of quota seats. The committee decides the claims before the first round.

### adm.TestResult

Purpose: the test mark and the merit position. Requirements: FR-ADM-10, FR-ADM-11, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicationId | int | No | FK | adm.Application | composite key with AdmissionUnitId |
| AdmissionUnitId | int | No | FK | adm.Application | Denormalized: part of the composite key; needed for the unique position |
| IsPresent | bit | No | | | |
| Marks | decimal(5,2) | Yes | | | null when absent |
| MeritPosition | int | Yes | | | Denormalized: the merit list as it was published (BR-28). Null when absent or below the pass mark |
| TieBrokenBy | nvarchar(30) | Yes | | | HscGpa, SscGpa, EarlierApplication: how the place among equal marks was decided, for the list of ties |
| ImportBatchId | int | No | FK | sec.ImportBatch.Id | |

Indexes: `UX_TestResult_ApplicationId` (unique), `UX_TestResult_AdmissionUnitId_MeritPosition` (unique, where `MeritPosition IS NOT NULL`), `IX_TestResult_ApplicationId_AdmissionUnitId`, `IX_TestResult_ImportBatchId`.
Check constraints: `CK_TestResult_Marks`: `(IsPresent = 1 AND Marks IS NOT NULL AND Marks >= 0) OR (IsPresent = 0 AND Marks IS NULL)`; `CK_TestResult_Merit`: `MeritPosition IS NULL OR (IsPresent = 1 AND MeritPosition >= 1)`; `CK_TestResult_Tie`: `TieBrokenBy IS NULL OR (MeritPosition IS NOT NULL AND
TieBrokenBy IN ('HscGpa', 'SscGpa', 'EarlierApplication'))`.
Seed data: none.

A second import before the publication corrects the marks and makes the list again; the audit log keeps the old marks. After the publication the marks are fixed (open point 2).

### adm.DepartmentChoice

Purpose: the departments in the order that the applicant wants. Requirements: FR-ADM-12, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicationId | int | No | FK | adm.Application | composite key with AdmissionUnitId |
| UnitDepartmentId | int | No | FK | adm.UnitDepartment | composite key with AdmissionUnitId |
| AdmissionUnitId | int | No | FK | adm.Application, adm.UnitDepartment | Denormalized: part of both composite keys, so that only departments of the unit can be chosen |
| Rank | tinyint | No | | | 1 is the first choice |
| RemovedAt | datetimeoffset(0) | Yes | | | replaced before the window closed |

Indexes: `UX_DepartmentChoice_ApplicationId_Rank` and `UX_DepartmentChoice_ApplicationId_UnitDepartmentId` (both unique, where `RemovedAt IS NULL`), `IX_DepartmentChoice_ApplicationId_AdmissionUnitId`, `IX_DepartmentChoice_UnitDepartmentId_AdmissionUnitId`.
Check constraints: `CK_DepartmentChoice_Rank`: `>= 1`.
Seed data: none.

A new order removes the old rows and adds new ones in one transaction. An applicant who chose nothing gets no seat.

### adm.Allocation

Purpose: a seat given to an applicant. Requirements: FR-ADM-13 to FR-ADM-16, FR-ADM-18, BR-28. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ApplicationId | int | No | FK | adm.Application | composite key with AdmissionUnitId |
| UnitDepartmentId | int | No | FK | adm.UnitDepartment | composite key with AdmissionUnitId |
| AdmissionUnitId | int | No | FK | adm.Application, adm.UnitDepartment | Denormalized: part of both composite keys |
| AllocationRoundId | int | No | FK | adm.AllocationRound.Id | |
| QuotaCategoryId | int | Yes | FK | adm.QuotaCategory.Id | a quota seat; null: a merit seat |
| Status | nvarchar(30) | No | | | Allocated, Confirmed (fee paid and documents verified), Migrated (moved up), Lapsed (not paid in time), Cancelled, Admitted (closure) |
| PreviousAllocationId | int | Yes | FK | adm.Allocation | composite key with ApplicationId: the lower choice of the same applicant that this one replaces |
| ConfirmedAt | datetimeoffset(0) | Yes | | | |
| EndedAt | datetimeoffset(0) | Yes | | | for Migrated, Lapsed and Cancelled |
| EndReason | nvarchar(500) | Yes | | | for example "admission confirmed in Unit A" (FR-ADM-15) |

Indexes: `UX_Allocation_ApplicationId_Current` (unique on ApplicationId, where `EndedAt IS NULL`): one seat at a time; `UX_Allocation_Id_ApplicationId` (unique constraint), `UX_Allocation_PreviousAllocationId_ApplicationId` (unique, where `PreviousAllocationId IS NOT NULL`), `IX_Allocation_ApplicationId_AdmissionUnitId`, `IX_Allocation_UnitDepartmentId_AdmissionUnitId`, `IX_Allocation_UnitDepartmentId_Status` (free seats),
`IX_Allocation_AllocationRoundId`, `IX_Allocation_QuotaCategoryId`.
Check constraints: `CK_Allocation_Status`; `CK_Allocation_Ended`: `EndedAt` and `EndReason` are both set for Migrated, Lapsed and Cancelled, and both null otherwise; `CK_Allocation_Confirmed`: `Status NOT IN ('Confirmed', 'Admitted') OR ConfirmedAt IS NOT NULL`.
Seed data: none.

- **Who takes part:** selected applicants with a choice, whose application is Complete and has no `SelectionEndedAt`, in departments that are not closed. An Admitted seat never moves.
- **A round** first ends the seats whose deadline passed unpaid (Lapsed, with `SelectionEndedAt`: the applicant does not come back, open point 13), then fills quota seats from the accepted claims, then the merit seats, by merit and choice. Quota seats that no claim fills become merit seats in the last round (open point 3).
- **Moving up.** Whoever has a seat that is not the first choice, and has not stopped migration, gets a better one when it is free. The new row is Confirmed at once when the old one was, and the old seat is free in the same round.
- **One unit** (FR-ADM-15): confirming a seat cancels the seats of the other applications and sets their `SelectionEndedAt`, in the same transaction. They stay out, also when the confirmed admission is cancelled later.
- **A payment after the seat was released** (FR-ADM-17) settles nothing: the due is cancelled, so the money is a credit in the ledger, which the Accountant's list shows for a refund (FIN1).

### adm.DepartmentClosure

Purpose: the closure of a department's admission. Requirements: FR-ADM-16, SR-06, SR-12, BR-04. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| UnitDepartmentId | int | No | UX | adm.UnitDepartment.Id | |
| BatchId | int | No | UX | aca.Batch.Id | the new batch |
| ClosedAt | datetimeoffset(0) | No | | | |
| VacantSeats | smallint | No | | | Denormalized: reported as it was at the closure (FR-ADM-16) |

Indexes: `UX_DepartmentClosure_UnitDepartmentId`, `UX_DepartmentClosure_BatchId`.
Check constraints: `CK_DepartmentClosure_VacantSeats`: `>= 0`.
Seed data: none.

**One transaction per department** (SR-06): the Confirmed allocations, in the order of the merit position, get rolls 1, 2, 3 ...; for each one the student with ID, section, first status and placement (STU1), the copies of the examinations and documents, the student role and user
name of the account, the first registration (ACA2) and its dues (FIN1); `LedgerAccount.StudentId` and `Applicant.StudentId` are set, the allocation becomes Admitted. Seats that are still Allocated, because the fee or the documents are missing, become Lapsed, and what was paid is a credit for the refund list (FR-ADM-17). From then on the Facade refuses every confirmation, move and round for this department. If one step fails, nothing of the department is saved. When all departments are done, the circular is Closed.

## Changes to existing tables

### fin.LedgerAccount (one new column)

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| ApplicantId | int | Yes | FK | adm.Applicant.Id | the ledger of an applicant; stays when it becomes the student's |

New index: `UX_LedgerAccount_ApplicantId` (unique, where not null). `CK_LedgerAccount_Owner` becomes: `StudentId IS NOT NULL OR ApplicantId IS NOT NULL`.

### fin.FeeRate (one new column)

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| AdmissionUnitCode | nvarchar(5) | Yes | | | the application fee of one unit (Q-03); null: of every unit. The code and not a foreign key, because units are made anew in every circular |

`UX_FeeRate_Current` gets the new column. New check constraint: `CK_FeeRate_Unit`: `AdmissionUnitCode IS NULL OR DepartmentId IS NULL`.

## Permissions (seed of sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| ADM.Circular.View | AdmissionCommittee, Registrar |
| ADM.Circular.Manage | AdmissionCommittee |
| ADM.Applicant.View | AdmissionCommittee, Registrar |
| ADM.Applicant.Correct (with a reason) | AdmissionCommittee |
| ADM.IdentityNumber.View | AdmissionCommittee, Registrar (NFR-PRV-02; the Facade refuses any other role) |
| ADM.Equivalence.Approve | AdmissionCommittee |
| ADM.TestResult.Manage (import, merit list, publication) | AdmissionCommittee |
| ADM.Allocation.Manage (rounds, documents, quota claims) | AdmissionCommittee |
| ADM.Closure.Run | AdmissionCommittee |
| ADM.Report.Export (export) | AdmissionCommittee, Registrar |

An applicant sees and changes only the own data, without a permission. The reports of Section 12.1 open with `ADM.Applicant.View`. An import of test marks needs `ADM.TestResult.Manage` and not `SEC.Import.Run`.

## Audit log

Changes to all tables go to the audit log. The personal columns of `adm.Applicant`, `adm.ApplicantExam` and `adm.ApplicantExamSubject` are logged as "changed" without the values, because they must be anonymised after 2 years (SEC1); so is `PersonKey`. The rows of an import, a round and a closure are one
entry per run. Every opening of a document or an identity number is logged (NFR-PRV-01).

## Relationships

The `CreatedBy` and `UpdatedBy` links are left out.

```mermaid
erDiagram
    Circular ||--o{ AdmissionUnit : has
    AdmissionUnit ||--o{ UnitDepartment : covers
    Department ||--o{ UnitDepartment : "takes part in"
    Circular ||--o{ QuotaCategory : declares
    QuotaCategory ||--o{ QuotaSeat : has
    UnitDepartment ||--o{ QuotaSeat : reserves
    Circular ||--o{ AllocationRound : plans
    UnitDepartment ||--|| EligibilityRule : asks
    EligibilityRule ||--o{ EligibilityRuleGroup : accepts
    EligibilityRule ||--o{ EligibilityRuleSubject : asks
    Subject ||--o{ EligibilityRuleSubject : in
    ExamBoard |o--o{ ApplicantExam : held

    UserAccount ||--o{ Applicant : "signs in as"
    Circular ||--o{ Applicant : attracts
    Applicant ||--o{ ApplicantExam : passed
    ApplicantExam ||--o{ ApplicantExamSubject : "graded in"
    Subject |o--o{ ApplicantExamSubject : "is"
    Applicant ||--o{ ApplicantDocument : uploads
    ApplicantExam ||--o{ Equivalence : "judged by"
    ApprovalRecord |o--o{ Equivalence : authorises

    Applicant ||--o{ Application : makes
    AdmissionUnit ||--o{ Application : receives
    Application ||--o{ ApplicationQuota : claims
    QuotaCategory ||--o{ ApplicationQuota : "claimed in"
    Application ||--o| TestResult : gets
    ImportBatch ||--o{ TestResult : brings
    Application ||--o{ DepartmentChoice : ranks
    UnitDepartment ||--o{ DepartmentChoice : "ranked in"
    Application ||--o{ Allocation : gets
    UnitDepartment ||--o{ Allocation : gives
    AllocationRound ||--o{ Allocation : makes
    Allocation |o--o| Allocation : "moves up from"
    UnitDepartment ||--o| DepartmentClosure : "ends with"
    Batch ||--o| DepartmentClosure : "filled by"

    Applicant |o--o| Student : becomes
    Applicant ||--o| LedgerAccount : owns
    Due |o--o| Application : "application fee, admission fee"
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-ADM-01, BR-28, UR-33 | Circular, AdmissionUnit, UnitDepartment, QuotaCategory, QuotaSeat, AllocationRound, the three rule tables |
| FR-ADM-02, FR-SEC-04, NFR-INT-10 | UserAccount and VerificationToken (SEC1); Applicant |
| FR-ADM-03, Section 11.2 | Applicant, ApplicantExam, ApplicantExamSubject, ApplicantDocument, Application |
| FR-ADM-04, BR-27 | the rule tables with GradeConversion; Application.Status Ineligible |
| FR-ADM-05 | GradeConversion, Equivalence |
| FR-ADM-06 | `UX_Application_ApplicantId_AdmissionUnitId` for one account, `UX_Applicant_CircularId_PersonKey` for two; ExamBoard |
| FR-ADM-07 | Application.FeeDueId and CompletedAt; the receipt of FIN1 |
| FR-ADM-08 | ApplicantNo, TestRoll, the photo and signature, AdmissionUnit.TestAt and TestVenue; the PDF is made when it is opened |
| FR-ADM-09, UI-28 | worked out from Application, AdmissionUnit, TestResult and Allocation |
| FR-ADM-10, SR-18 | TestResult with ImportBatch |
| FR-ADM-11, FR-WEB-05 | TestResult.MeritPosition and TieBrokenBy; AdmissionUnit.ResultPublishedAt and SelectedUpTo |
| FR-ADM-12 | DepartmentChoice |
| FR-ADM-13, FR-ADM-14 | Allocation, AllocationRound, ApplicationQuota; Application.MigrationStoppedAt and DocumentsVerifiedAt |
| FR-ADM-15 | Allocation Cancelled with its reason |
| FR-ADM-16, SR-06, BR-04 | DepartmentClosure |
| FR-ADM-17 | the credit of the ledger (FIN1) |
| FR-ADM-18 | Allocation Cancelled; Circular.RefundsAllowed; Refund (FIN1) |
| FR-ADM-19, Section 12.2 | the 12 events of SEC1 |
| FR-ADM-20, Section 12.1 | applicants: Application with ApplicantExam.GroupName and the due; merit, choices, rounds, moves and vacant seats: TestResult, DepartmentChoice, Allocation; admitted by department and quota: Allocation Admitted |
| FR-FIN-09 | LedgerAccount.ApplicantId |
| FR-WEB-04 | the Published circular |
| NFR-PRV-02 to NFR-PRV-04 | IdentityNumberCiphertext, AnonymisedAt, DataUseAcceptedAt |
| Section 11.1 | the 11 admission entities; "allocation" with round, department and status |
| Section 13 | Eligibility rules and admission units: the template and each circular |

## Open points for the product owner

Approving ADM1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Who is "selected"** (Q-81). Proposed: the committee may set a pass mark per unit before the merit list is made, and with the publication the last merit position that may rank departments. It can raise that position while seats are vacant.
2. **A wrong test mark after the publication** (Q-82). Proposed: the marks are fixed. A mistake is settled by the committee outside the system before the first round; no requirement describes a correction.
3. **Quota seats that nobody fills** (Q-83). Proposed: they are part of the department's seats and become merit seats in the last round.
4. **The admission fee after a move** to another department with another fee. Proposed: the fee is paid once, for the first seat, and a move changes nothing.
5. **One fee deadline per round.** FR-ADM-01 names one deadline, but a seat that passes to the next round needs a later one. Proposed: one per round.
6. **The form of the applicant ID.** Proposed: two digits of the year and six digits, for example 27000123. It cannot be taken for a student ID on a page, because each page names what it shows.
7. **Points of the national grades** (A+ 5.00 to F 0.00) are not in the specification. Proposed: the scale of the education boards. They are needed for the subject conditions.
8. **Who enters the group of an O and A Level applicant?** The rules of CSE and Civil Engineering ask for Science. Proposed: the committee decides it with the equivalence.
9. **One unit per department**, because the rolls follow one merit list. Proposed.
10. **Who does what** is only partly stated. Proposed: the permissions above.
11. **An equivalence that is approved after the window** (FR-ADM-05). Proposed: the circular has its own last day for the application fee, a few days after the window, so that these applicants can still pay.
12. **One person, one account per intake.** FR-ADM-06 blocks a second application to the same unit. Proposed: a second account with the same two examinations is refused altogether, because otherwise one person could be admitted in two units (BR-28).
13. **A seat that lapsed.** Proposed: who does not pay in time is out of all later rounds of that unit, because the seat would otherwise come back to the same person.
14. **A Diploma** also needs a decision of the committee, because its GPA is on another scale. FR-ADM-05 names only O and A Level and foreign results. Proposed.
15. **Subject conditions for A Level applicants** (Q-84). An A Level certificate has "Mathematics" and not "Higher Mathematics", and often no English. Proposed: with the equivalence, the committee names the subject of the list that each A Level subject counts as; a condition without a matching subject fails.
16. **O Level grades 9 to 1.** Proposed: the committee names the letter with the equivalence, and not the applicant.
