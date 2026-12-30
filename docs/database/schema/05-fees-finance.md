# Schema: Fees and Finance (FIN1)

- Status: Approved on 2026-12-30; built by the migrations `FIN1_FeesFinance` and `FIN1_FeeTypeChecks` (two checks of `fin.FeeType`)
- Requirements covered: FR-FIN-01 to FR-FIN-17; BR-37 to BR-43; the opening balances of FR-SEC-14; the "Fee types and amounts" of Section 13; SR-12,
  SR-19; NFR-INT-01 to NFR-INT-06; UR-08, UR-12, UR-35, UR-36; the finance reports of Section 12.1; the fee schedule of Q-03
- Depends on approved keys: SEC1, ACA1, STU1
- **Needs before its migration:** ACA2, because three columns are added to its tables. The applicants come later with ADM1, which adds one column here
- Size: 16 new tables in `fin`, new seed rows (16 fee types, 57 provisional rates, 13 permissions with their matrix rows). Three existing tables change:
  `aca.Registration` gets two columns, `aca.AttendanceStanding` one, and `sec.ImportBatch` accepts one more type of file

## Conventions used in this file

- "Audited: yes" means that the table also has `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` and `RowVersion`, as defined in
  `07-administration-security.md`, so the columns are not repeated.
- All foreign keys are `ON DELETE NO ACTION`. No row of this module is ever deleted (BR-42).
- All money is `decimal(18,2)` in Taka.
- "The Facade" is the business layer: it checks what one row cannot show.
- **Two people at once (SR-12).** Every step that changes what somebody owes also writes the row of `fin.LedgerAccount`, so its `RowVersion` finds a payment, a
  waiver and a cancellation that meet at the same moment. A payment callback that loses is simply tried again.

## How the tables follow the work

1. **A rate** (`FeeRate`) says what a fee costs, for which department and batches and from which semester.
2. **A due** (`Due`) is made automatically by the step that causes it (FR-FIN-03), in the same transaction, with the amount of that day. A later rate never changes it.
   The causing row holds the link to its due: the registration, the attendance standing, the entry form, the readmission, the request.
3. **An online payment** starts as an attempt (`GatewayPayment`) with the chosen dues. Only when the gateway confirms the right amount does it become a `Payment`.
4. **A bank deposit** is a `Payment` at once, entered by the Accountant with the slip number.
5. **A payment** settles whole dues (`PaymentAllocation`) and gets a `Receipt`. What it does not settle is a credit.
6. **The ledger** (`LedgerEntry`) gets one line for each of these steps. It is append-only: a mistake is taken back by a line that refers to the wrong one. The balance is the sum
   of the lines and is never stored.

## Tables: fees

### fin.FeeType

Purpose: the kinds of fee. Requirements: FR-FIN-01, FR-FIN-10, FR-FIN-14, BR-37. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Code | nvarchar(30) | No | UX | | fixed; the code of the software uses it |
| Name | nvarchar(100) | No | UX | | |
| ChargeUnit | nvarchar(30) | No | | | PerSemester, PerCourse, PerApplication, PerRequest, PerEvent (once for what caused it, such as a fine) |
| DueDays | smallint | Yes | | | calendar days from the cause to the due date. Null: the date comes from the calendar (SR-05) or, for the admission fee, from the circular |
| LapsesUnpaid | bit | No | | | 1: when the due date passes unpaid, the request and its due are cancelled instead of becoming overdue (open point 4) |
| IsActive | bit | No | | | default 1 |

Indexes: `UX_FeeType_Code`, `UX_FeeType_Name`.
Check constraints: `CK_FeeType_ChargeUnit`; `CK_FeeType_DueDays`: null or `BETWEEN 0 AND 365`; `CK_FeeType_Lapses`: `LapsesUnpaid = 0 OR (ChargeUnit = 'PerRequest' AND DueDays IS NOT NULL)`.
Seed data (the amounts are the provisional ones of Q-03, the days are proposals):

| Code | Unit | Due date | Amount |
|---|---|---|---|
| Application | PerApplication | the end of the application window (ADM1) | 1,200 |
| Admission | PerEvent | the deadline of the circular (ADM1) | 6,000 |
| Semester | PerSemester | calendar, SemesterFeeDue | 2,000 |
| Examination | PerSemester | calendar, ExaminationFeeDue | 3,000 |
| Retake | PerCourse | calendar, ExaminationFeeDue | 1,000 |
| Improvement | PerCourse | calendar, ExaminationFeeDue | 1,000 |
| SpecialExamination | PerCourse | 7 days | 1,500 |
| NonCollegiateFine | PerEvent | 7 days | 1,000 |
| Readmission | PerEvent | 15 days | 3,000 |
| LateFine | PerEvent | 7 days | 500 |
| Rescrutiny | PerRequest | 7 days, lapses | 800 |
| Transcript | PerRequest | 15 days, lapses | 700 |
| Certificate | PerRequest | 15 days, lapses | 315 |
| DuplicateCertificate | PerRequest | 15 days, lapses | 415 |
| IdCard | PerRequest | 15 days, lapses | 200 |
| OpeningBalance | PerEvent | the date in the import file | none |

### fin.FeeRate

Purpose: the amount of a fee, with the department, the batches and the semester from which it applies. Requirements: FR-FIN-01, FR-FIN-02, BR-37, SR-03, Q-03. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| FeeTypeId | int | No | FK | fin.FeeType.Id | |
| DepartmentId | int | Yes | FK | aca.Department.Id | null only for the application fee, which is per admission unit; ADM1 adds the unit |
| CourseType | nvarchar(30) | Yes | | | Theory, Sessional, ProjectThesis, Internship, VivaVoce: a part of the examination fee that is charged per course of this type (open point 2). Null: one amount |
| FromAdmissionYear | smallint | No | | | the first batch it is for; it holds for later batches until one has its own rate |
| EffectiveFrom | date | No | | | 1 January or 1 July: the first day of the semester from which it applies |
| Amount | decimal(18,2) | No | | | 0 is allowed: no fee |
| IsProvisional | bit | No | | | 1: an amount for development and testing (Q-03). The fee page shows it, and the go-live check refuses it |
| ApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type FEE, of the Syndicate; required unless provisional |
| VersionNo | int | No | | | 1, 2, 3 ... for the same fee, department, course type, year and date |
| SupersedesId | int | Yes | FK | fin.FeeRate.Id | the wrong or provisional rate that this one replaces |
| IsCurrent | bit | No | | | 0 once replaced. Denormalized: needed for the filtered unique index (versioning pattern) |

Indexes: `UX_FeeRate_Current` (unique on FeeTypeId, DepartmentId, CourseType, FromAdmissionYear, EffectiveFrom, where `IsCurrent = 1`; SQL Server treats two nulls as equal), `UX_FeeRate_SupersedesId`
(unique, where not null), `IX_FeeRate_FeeTypeId`, `IX_FeeRate_DepartmentId`, `IX_FeeRate_ApprovalRecordId`.
Check constraints: `CK_FeeRate_CourseType`; `CK_FeeRate_Amount`: `>= 0`; `CK_FeeRate_EffectiveFrom`: the day is 1 and the month is 1 or 7; `CK_FeeRate_FromAdmissionYear`: `BETWEEN 2000 AND 2100`;
`CK_FeeRate_Approval`: `IsProvisional = 1 OR ApprovalRecordId IS NOT NULL`; `CK_FeeRate_VersionNo`: `>= 1`.
Seed data: 57 provisional rows: the 14 fees other than Application and OpeningBalance for each of the four departments, and one for the application fee; from the admission year 2000 and from 2000-01-01.

- **The rate of a student** (FR-FIN-02) is looked up with the admission year of the **current** batch, so a readmitted student pays the rates of the new batch. Of the current rows of the department that have taken effect, the one with the
  latest `FromAdmissionYear` not after that year counts, and of these the one with the latest `EffectiveFrom`. For the examination fee the rows of the latest `EffectiveFrom` count together: when that date has amounts by course type, an older single amount no longer holds. The page
  refuses a single amount and amounts by course type for the same date.
- A new rate applies from a semester that has not started (SR-03). Only a provisional rate may be replaced for the running semester. Dues that exist keep their amount.

## Tables: what is owed

### fin.LedgerAccount

Purpose: the ledger of one person. Requirements: FR-FIN-09. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| StudentId | char(8) | Yes | FK | stu.Student.StudentId | null only for an applicant (ADM1) |

Indexes: `UX_LedgerAccount_StudentId` (unique, where not null).
Check constraints: `CK_LedgerAccount_Owner`: `StudentId IS NOT NULL`. ADM1 replaces it when it adds `ApplicantId`: at least one of the two is set.
Seed data: none. The migration adds one account for every student who exists; from then on the account is made with the student.

**Admission closure.** The account of an admitted applicant gets the `StudentId`. The dues, payments and receipts are then in the student's ledger without being copied, and keep their numbers.

### fin.Due

Purpose: an amount that somebody owes. Requirements: FR-FIN-02 to FR-FIN-04, FR-FIN-08, FR-FIN-10, FR-FIN-14, FR-SEC-14, BR-37, BR-39. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| LedgerAccountId | int | No | FK | fin.LedgerAccount.Id | |
| FeeTypeId | int | No | FK | fin.FeeType.Id | |
| AcademicTermId | int | Yes | FK | aca.AcademicTerm.Id | the semester it belongs to; null for a request, an application or an opening balance |
| Description | nvarchar(200) | No | | | what the student reads, for example "Retake fee, CSE 2101" |
| Amount | decimal(18,2) | No | | | Denormalized: the sum of its lines, fixed when the due is made, because a due never changes (FR-FIN-11) |
| DueDate | date | No | | | the last day to pay |
| Status | nvarchar(30) | No | | | Open, Settled, Cancelled. Denormalized: follows from the ledger, but the registration, the admit card and the clearance check it at every request (FR-FIN-10) |
| CancelledAt | datetimeoffset(0) | Yes | | | |
| CancellationReason | nvarchar(500) | Yes | | | |
| ImportBatchId | int | Yes | FK | sec.ImportBatch.Id | set for an opening balance (FR-SEC-14) |

Indexes: `UX_Due_Id_LedgerAccountId` (unique constraint; the payments refer to it), `IX_Due_LedgerAccountId_Status_DueDate`, `IX_Due_Status_DueDate` (defaulters; dues that lapse), `IX_Due_FeeTypeId`, `IX_Due_AcademicTermId`, `UX_Due_OpeningBalance` (unique on LedgerAccountId, where `ImportBatchId IS NOT NULL AND Status <> 'Cancelled'`), `IX_Due_ImportBatchId`.
Check constraints: `CK_Due_Status`; `CK_Due_Amount`: `> 0`; `CK_Due_Cancelled`: `CancelledAt` and `CancellationReason` are both set when the status is Cancelled, and both null otherwise.
Seed data: none.

- **Overdue** is computed: Open, and `DueDate` before today (BR-39).
- **What is still to pay** is `Amount` less the waiver in force and less the allocations in force. The due is Settled when nothing is left.
- A rate of 0 makes no due.
- **Once per cause.** The unique links of the causing rows keep a second run or a double click from making a second due; the late fine is made with the late action itself (FR-FIN-14).
- The due date can move when the calendar date moves, or when a step below opens the due again, as long as the due is Open. The audit log keeps the old date. Nothing else of a due changes except its status.
- **Status of the student** (FR-FIN-04): no new semester due unless the student is Active. Cancelling a registration, an entry form or a request cancels its Open dues. When a Settled due is cancelled, its money becomes a credit (open point 5).
- **Lapsing** (`LapsesUnpaid`) cancels only a due of a request on which nobody has worked yet, and not while an online payment for it is Pending.
- **An opening balance** is one due per student, so a file that is imported twice is refused.

### fin.DueLine

Purpose: how the amount of a due was made up. Requirements: FR-FIN-01, FR-FIN-02, BR-37, NFR-DAT-02. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| DueId | int | No | FK | fin.Due.Id | |
| FeeRateId | int | No | FK | fin.FeeRate.Id | the rate that was used; its row never changes |
| Quantity | smallint | No | | | 1, or the number of courses of a course type |

Indexes: `UX_DueLine_DueId_FeeRateId` (unique), `IX_DueLine_FeeRateId`.
Check constraints: `CK_DueLine_Quantity`: `>= 1`.
Seed data: none.

An opening balance has no line, because it follows from no rate. Every other due has at least one.

### fin.Waiver

Purpose: a full or half free-studentship for one semester. Requirements: FR-FIN-15, BR-40, BR-41. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| LedgerAccountId | int | No | FK | fin.LedgerAccount.Id | |
| AcademicTermId | int | No | FK | aca.AcademicTerm.Id | |
| Share | nvarchar(30) | No | | | Full, Half |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | type WAIV |
| DueId | int | Yes | FK | fin.Due | composite key with LedgerAccountId: the semester fee that it reduces. Null while the decision came before the due |
| Amount | decimal(18,2) | Yes | | | Denormalized: the reduction, fixed when it is applied (FR-FIN-11) |
| RevokedAt | datetimeoffset(0) | Yes | | | entered by mistake, or taken back by a new decision |
| RevocationReason | nvarchar(500) | Yes | | | |
| RevocationApprovalRecordId | int | Yes | FK | sec.ApprovalRecord.Id | type WAIV; required when a new decision takes it back, not for a typing mistake (BR-41) |

Indexes: `UX_Waiver_LedgerAccountId_AcademicTermId` (unique, where `RevokedAt IS NULL`), `UX_Waiver_DueId` (unique, where `DueId IS NOT NULL AND RevokedAt IS NULL`), `UX_Waiver_Id_LedgerAccountId` (unique constraint), `IX_Waiver_DueId_LedgerAccountId`,
`IX_Waiver_AcademicTermId`, `IX_Waiver_ApprovalRecordId`, `IX_Waiver_RevocationApprovalRecordId`.
Check constraints: `CK_Waiver_Share`; `CK_Waiver_Applied`: `DueId` and `Amount` are both null or both set; `CK_Waiver_Amount`: null or `> 0`; `CK_Waiver_Revoked`: `RevokedAt` and `RevocationReason` are both null or both set, and `RevocationApprovalRecordId` is null while `RevokedAt` is null.
Seed data: none.

A waiver recorded before the semester fee exists is applied in the step that makes the due. When the fee is already paid, the waiver leaves a credit (FR-FIN-12, open point 5).

**A due that is cancelled takes its waiver with it**: the waiver is revoked in the same transaction. When a registration is restored in the same semester (ACA2), the step makes a new due, writes it to `Registration.SemesterFeeDueId`, and adds the waiver again with the same `ApprovalRecordId`.
What was paid for the cancelled due is a credit by then and is used for the new one in that same step.

## Tables: online payment

### fin.GatewayPayment

Purpose: one attempt to pay online. Requirements: FR-FIN-05, FR-FIN-08, FR-FIN-13, FR-FIN-17, SR-19, NFR-INT-01 to NFR-INT-06, ADR-0009. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| LedgerAccountId | int | No | FK | fin.LedgerAccount.Id | |
| Gateway | nvarchar(30) | No | | | the adapter: Fake, Bkash. A new channel adds a value (Q-01) |
| OrderNo | nvarchar(40) | No | UX | | the number that we give to the gateway; random part, so nobody can guess another one |
| Amount | decimal(18,2) | No | | | the sum of the chosen dues when the payment started |
| ServiceCharge | decimal(18,2) | No | | | default 0: the charge of the gateway, shown to the payer before paying. Part of no due (FR-FIN-17) |
| Status | nvarchar(30) | No | | | Pending, Successful, Failed, Unconfirmed, Mismatch |
| TransactionId | nvarchar(100) | Yes | | | from the gateway; identifies the payment (NFR-INT-02) |
| ReceivedAmount | decimal(18,2) | Yes | | | what the gateway says was paid, without the service charge |
| CompletedAt | datetimeoffset(0) | Yes | | | when the last status came |
| NextCheckAt | datetimeoffset(0) | Yes | | | when the job asks the gateway: 30 minutes after the start, then every 10 minutes for 24 hours (NFR-INT-03) |
| FailureReason | nvarchar(500) | Yes | | | for the payer, with what to do |
| ResolvedAt | datetimeoffset(0) | Yes | | | when the Accountant settled a mismatch or an unconfirmed payment |
| ResolvedBy | int | Yes | FK | sec.UserAccount.Id | |
| Resolution | nvarchar(500) | Yes | | | what was done |

Indexes: `UX_GatewayPayment_OrderNo`, `UX_GatewayPayment_Gateway_TransactionId` (unique, where `TransactionId IS NOT NULL`), `UX_GatewayPayment_Id_LedgerAccountId` (unique constraint), `IX_GatewayPayment_LedgerAccountId`, `IX_GatewayPayment_NextCheckAt` (where
`NextCheckAt IS NOT NULL`), `IX_GatewayPayment_Status_CreatedAt`, `IX_GatewayPayment_ResolvedBy`.
Check constraints: `CK_GatewayPayment_Gateway`; `CK_GatewayPayment_Status`; `CK_GatewayPayment_Amount`: `Amount > 0 AND ServiceCharge >= 0`; `CK_GatewayPayment_Successful`: `Status NOT IN ('Successful', 'Mismatch') OR (TransactionId IS NOT NULL AND ReceivedAmount IS NOT NULL AND CompletedAt IS NOT NULL)`;
`CK_GatewayPayment_Match`: `(Status <> 'Successful' OR ReceivedAmount = Amount) AND (Status <> 'Mismatch' OR ReceivedAmount <> Amount)`; `CK_GatewayPayment_Resolved`: `ResolvedAt`, `ResolvedBy` and `Resolution` are all null or all set.
Seed data: none.

- No card number, PIN or wallet number is stored (NFR-INT-06).
- **Successful** makes the `Payment`, its allocations, its receipt and the ledger lines in one transaction.
- **A late answer.** A Failed or Unconfirmed attempt becomes Successful when the gateway confirms it later. A Successful one never changes again.
- **A mismatch** settles nothing. The Accountant ends it by recording what really arrived as a `Payment`, for dues of exactly that amount or for a refund.
- **An Unconfirmed attempt** gets a `Payment` by hand only when a settlement line of the gateway proves the money; otherwise the Accountant ends it without one. If the gateway confirms an attempt that has its `Payment` already, only the attempt is updated, and the
  callback is kept as Repeated.

### fin.GatewayPaymentDue

Purpose: the dues chosen for an online payment. Requirements: FR-FIN-08, NFR-INT-05. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| GatewayPaymentId | int | No | FK | fin.GatewayPayment | composite key with LedgerAccountId |
| DueId | int | No | FK | fin.Due | composite key with LedgerAccountId |
| LedgerAccountId | int | No | FK | fin.GatewayPayment, fin.Due | Denormalized: part of both composite keys, so that nobody pays the due of another person by mistake |
| Amount | decimal(18,2) | No | | | what was still to pay for this due. Denormalized: a waiver may change it before the money arrives |

Indexes: `UX_GatewayPaymentDue_GatewayPaymentId_DueId` (unique), `IX_GatewayPaymentDue_GatewayPaymentId_LedgerAccountId`, `IX_GatewayPaymentDue_DueId_LedgerAccountId`.
Check constraints: `CK_GatewayPaymentDue_Amount`: `> 0`.
Seed data: none.

If a chosen due was settled or cancelled in the meantime, or a waiver changed it, the money is still recorded as a payment. It settles the chosen dues that still fit in full, and the rest stays as a credit for the Accountant's list.

### fin.GatewayCallback

Purpose: every message that arrived from a gateway, also a wrong or repeated one. Requirements: FR-FIN-05, NFR-INT-01, NFR-INT-02, SR-19. Audited: no (append-only; it has no user).

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| Gateway | nvarchar(30) | No | | | |
| ReceivedAt | datetimeoffset(0) | No | IX | | |
| SourceAddress | nvarchar(45) | Yes | | | IP address |
| IsVerified | bit | No | | | the signature or token was right |
| OrderNo | nvarchar(40) | Yes | | | as sent; may name no attempt of ours, so it is no foreign key |
| TransactionId | nvarchar(100) | Yes | | | as sent |
| Amount | decimal(18,2) | Yes | | | as sent |
| GatewayPaymentId | int | Yes | FK | fin.GatewayPayment.Id | when the attempt was found |
| Outcome | nvarchar(30) | No | IX | | Applied, Repeated, Rejected (not verified), Unknown (no such attempt) |
| Payload | nvarchar(4000) | Yes | | | the message, with everything that is not named above taken out first if it could be card or wallet data |

Indexes: `IX_GatewayCallback_ReceivedAt`, `IX_GatewayCallback_Outcome_ReceivedAt`, `IX_GatewayCallback_GatewayPaymentId`.
Check constraints: `CK_GatewayCallback_Gateway`; `CK_GatewayCallback_Outcome`; `CK_GatewayCallback_Verified`: `IsVerified = 1 OR Outcome = 'Rejected'`.
Trigger: `TR_GatewayCallback_AppendOnly` refuses every UPDATE and DELETE.
Seed data: none.

A rejected callback also makes a security incident (SEC1).

### fin.GatewaySettlementLine

Purpose: what the gateway says it paid to the university, for the reconciliation. Requirements: FR-FIN-13. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ImportBatchId | int | No | FK | sec.ImportBatch.Id | the settlement file that the Accountant imported |
| Gateway | nvarchar(30) | No | | | |
| TransactionId | nvarchar(100) | No | | | matched with `fin.GatewayPayment`; a line without a match is a finding of the report, so it is no foreign key |
| SettledOn | date | No | | | |
| LineReference | nvarchar(100) | No | | | the gateway's own number of the line, or the settlement date and the position in the file where it has none |
| Amount | decimal(18,2) | No | | | negative when the gateway took money back |

Indexes: `UX_GatewaySettlementLine_Gateway_TransactionId_LineReference` (unique): importing a file twice adds nothing, and two equal refunds of one transaction are both kept; `IX_GatewaySettlementLine_ImportBatchId`, `IX_GatewaySettlementLine_SettledOn`.
Check constraints: `CK_GatewaySettlementLine_Gateway`; `CK_GatewaySettlementLine_Amount`: `<> 0`.
Seed data: none.

The report compares by gateway and transaction ID: settled and recorded with the same amount, with another amount, settled but not recorded, recorded but not settled, and the attempts that are Mismatch or Unconfirmed.

## Tables: money received

### fin.Payment

Purpose: money that the university received. Requirements: FR-FIN-05 to FR-FIN-08, FR-FIN-11, BR-39, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| LedgerAccountId | int | No | FK | fin.LedgerAccount.Id | |
| Channel | nvarchar(30) | No | | | Online, BankBooth |
| GatewayPaymentId | int | Yes | FK | fin.GatewayPayment | composite key with LedgerAccountId; for Online |
| BankSlipNumber | nvarchar(50) | Yes | | | for BankBooth |
| Amount | decimal(18,2) | No | | | |
| PaidOn | date | No | | | the day of the online payment or of the deposit |
| ReversedAt | datetimeoffset(0) | Yes | | | the entry was wrong, for example on the wrong student (FR-FIN-11) |
| ReversalReason | nvarchar(500) | Yes | | | |

Indexes: `UX_Payment_GatewayPaymentId` (unique, where `GatewayPaymentId IS NOT NULL`): a repeated callback can never add a second payment; `UX_Payment_BankSlipNumber` (unique, where `BankSlipNumber IS NOT NULL AND ReversedAt IS NULL`),
`UX_Payment_Id_LedgerAccountId` (unique constraint), `IX_Payment_LedgerAccountId`, `IX_Payment_PaidOn_Channel` (the collection), `IX_Payment_GatewayPaymentId_LedgerAccountId`.
Check constraints: `CK_Payment_Channel`; `CK_Payment_Source`: `(Channel = 'Online' AND GatewayPaymentId IS NOT NULL AND BankSlipNumber IS NULL) OR (Channel = 'BankBooth' AND BankSlipNumber IS NOT NULL AND GatewayPaymentId IS NULL)`; `CK_Payment_Amount`: `> 0`;
`CK_Payment_Reversed`: `ReversedAt` and `ReversalReason` are both null or both set; `CK_Payment_OnlineStays`: `Channel = 'BankBooth' OR ReversedAt IS NULL`, because online money did arrive and only a refund returns it.
Seed data: none.

- Nothing of a payment is ever edited; only the two reversal columns are written, once. A wrong bank entry is reversed and entered again: its dues are Open again, and the receipt is void.
- **Limits of a reversal.** It is refused while the payment has a refund that is not cancelled. A due that is Open again after its due date gets a new date, which the Accountant enters. A registration that was Confirmed with it stays Confirmed; the open due blocks the
  admit card once it is overdue (FR-FIN-10).
- **A deposit that fits no due** (another amount, or a due that has lapsed) is still recorded, because the bank has the money. It settles the chosen dues that it covers in full, and the rest is a credit.
- There is no channel for cash (BR-39).

### fin.PaymentAllocation

Purpose: which dues a payment settled. Requirements: FR-FIN-08, FR-FIN-16. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| PaymentId | int | No | FK | fin.Payment | composite key with LedgerAccountId |
| DueId | int | No | FK | fin.Due | composite key with LedgerAccountId |
| LedgerAccountId | int | No | FK | fin.Payment, fin.Due | Denormalized: part of both composite keys |
| Amount | decimal(18,2) | No | | | all that was still to pay for the due (BR-39) |
| ReleasedAt | datetimeoffset(0) | Yes | | | the money no longer pays this due: the payment was reversed, the due cancelled, or a waiver reduced it |
| ReleaseReason | nvarchar(500) | Yes | | | |

Indexes: `UX_PaymentAllocation_PaymentId_DueId` (unique, where `ReleasedAt IS NULL`), `IX_PaymentAllocation_PaymentId_LedgerAccountId`, `IX_PaymentAllocation_DueId_LedgerAccountId`.
Check constraints: `CK_PaymentAllocation_Amount`: `> 0`; `CK_PaymentAllocation_Released`: `ReleasedAt` and `ReleaseReason` are both null or both set.
Seed data: none.

"In force" means not released. The Facade keeps two sums right, in the transaction of every step, and the tests of FIN1 prove them:

- **Per payment:** its allocations in force plus its refunds that are not cancelled are at most its amount. The rest is its credit, so money can never be used twice. The Accountant uses the credit for an open due that it covers in full, or refunds it.
- **Per due:** its allocations in force plus the waiver in force are at most its amount. The due is Settled exactly when they are equal, and every allocation covers all that is still to pay at that moment.

| Step | What happens to the allocation |
|---|---|
| Settled due cancelled | released; the money is a credit, which is refunded in whole or in part, and the rest can pay another due |
| Waiver after the payment | released and made again with the lower amount; the difference is a credit |
| Waiver revoked | stays; the due is Open again for the part that the waiver had covered. The Accountant enters a new due date, so that it is not overdue at once |
| Bank payment reversed | released; the due is Open again |

### fin.Receipt

Purpose: the numbered receipt of a payment. Requirements: FR-FIN-07, Q-03 (receipts stay historically accurate). Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| PaymentId | int | No | UX | fin.Payment.Id | |
| ReceiptNo | nvarchar(20) | No | UX | | `R-YYYY-NNNNNN`, counted per calendar year (open point 7) |
| PayerName | nvarchar(200) | No | | | Denormalized: as printed; a later change of the name must not change an old receipt |
| PayerReference | nvarchar(30) | No | | | Denormalized: the student ID or application number, as printed |

Indexes: `UX_Receipt_PaymentId`, `UX_Receipt_ReceiptNo`.
Check constraints: `CK_Receipt_ReceiptNo`: `LIKE 'R-[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9][0-9][0-9]'`.
Seed data: none.

The PDF is made from this row and its lines whenever it is opened, so no file is stored and a later reprint is the same. The receipt of a reversed payment says VOID.

### fin.ReceiptLine

Purpose: what the receipt says the money was for. Requirements: FR-FIN-07, Q-03. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| ReceiptId | int | No | FK | fin.Receipt.Id | |
| LineNo | tinyint | No | | | |
| Description | nvarchar(200) | No | | | Denormalized: as printed, from the due; "Credit" for money that settled nothing |
| Amount | decimal(18,2) | No | | | Denormalized: as printed. The credit of the payment may be used later, and the receipt must not change |

Indexes: `UX_ReceiptLine_ReceiptId_LineNo` (unique).
Check constraints: `CK_ReceiptLine_Amount`: `> 0`; `CK_ReceiptLine_LineNo`: `>= 1`.
Seed data: none.

### fin.Refund

Purpose: money that goes back to a person. Requirements: FR-FIN-12, FR-ADM-17, FR-ADM-18, BR-40, BR-41. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | |
| PaymentId | int | No | FK | fin.Payment | composite key with LedgerAccountId: the payment that is returned, in whole or in part |
| LedgerAccountId | int | No | FK | fin.Payment | Denormalized: part of the composite key; the ledger page reads it |
| Amount | decimal(18,2) | No | | | |
| Reason | nvarchar(500) | No | | | |
| Method | nvarchar(30) | No | | | BankTransfer, MobileBanking, Cheque, Gateway |
| AccountReference | nvarchar(100) | No | | | where the money goes; shown only to the Accountant |
| ApprovalRecordId | int | No | FK | sec.ApprovalRecord.Id | type REF |
| Status | nvarchar(30) | No | IX | | RefundPending, Refunded, Cancelled |
| TransferReference | nvarchar(100) | Yes | | | from the bank or the gateway; recording it makes the refund Refunded |
| RefundedOn | date | Yes | | | |
| CancellationReason | nvarchar(500) | Yes | | | the transfer could not be made; the ledger line is taken back |

Indexes: `UX_Refund_Id_LedgerAccountId` (unique constraint), `IX_Refund_PaymentId_LedgerAccountId`, `IX_Refund_LedgerAccountId`, `IX_Refund_Status`, `IX_Refund_ApprovalRecordId`.
Check constraints: `CK_Refund_Method`; `CK_Refund_Status`; `CK_Refund_Amount`: `> 0`; `CK_Refund_Refunded`: `TransferReference` and `RefundedOn` are both set when the status is Refunded, and both null otherwise; `CK_Refund_Cancelled`: `CancellationReason` is set only when, and
always when, the status is Cancelled.
Seed data: none.

- A refund is at most the credit of **its own payment** (see `fin.PaymentAllocation`). To return a fee that settled a due, the due is cancelled in the same transaction, which makes the credit.
- A reversed payment cannot be refunded.

## Tables: the ledger

### fin.LedgerEntry

Purpose: one line of a ledger. Requirements: FR-FIN-09, FR-FIN-11, FR-FIN-12, BR-42. Audited: yes.

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| Id | int identity | No | PK | | the order of the lines |
| LedgerAccountId | int | No | FK | fin.LedgerAccount.Id | |
| EntryType | nvarchar(30) | No | | | see the table below |
| EntryDate | date | No | | | |
| Amount | decimal(18,2) | No | | | what the person owes grows with a positive amount and shrinks with a negative one |
| DueId | int | Yes | FK | fin.Due | each of the four with LedgerAccountId as a composite key; exactly one is set |
| PaymentId | int | Yes | FK | fin.Payment | |
| WaiverId | int | Yes | FK | fin.Waiver | |
| RefundId | int | Yes | FK | fin.Refund | |
| ReversesId | int | Yes | FK | fin.LedgerEntry | composite key with LedgerAccountId: the line that this one takes back, in whole or in part |
| Reason | nvarchar(500) | Yes | | | required with `ReversesId` |

| EntryType | Sign | Source | Reverses |
|---|---|---|---|
| Due | + | Due | |
| Payment | - | Payment | |
| Waiver | - | Waiver | |
| DueCancellation | - | Due | its Due line |
| PaymentReversal | + | Payment | its Payment line |
| WaiverReversal | + | Waiver | its Waiver line |
| Refund | + | Refund | the Payment line of the payment, for the amount that is returned |
| RefundReversal | - | Refund | its Refund line |

Indexes: `UX_LedgerEntry_Id_LedgerAccountId` (unique constraint), `UX_LedgerEntry_ReversesId` (unique, where `ReversesId IS NOT NULL AND EntryType <> 'Refund'`), `UX_LedgerEntry_DueId_EntryType`, `UX_LedgerEntry_PaymentId_EntryType`, `UX_LedgerEntry_WaiverId_EntryType`,
`UX_LedgerEntry_RefundId_EntryType` (each unique, where its source is not null): no step is booked twice; `IX_LedgerEntry_LedgerAccountId_Id`, `IX_LedgerEntry_ReversesId_LedgerAccountId`, `IX_LedgerEntry_EntryDate`.
Check constraints: `CK_LedgerEntry_EntryType`; `CK_LedgerEntry_Sign`: the amount is positive for Due, PaymentReversal, WaiverReversal and Refund, and negative for the others; `CK_LedgerEntry_Source`: exactly the source of the table above is set; `CK_LedgerEntry_Reverses`: `ReversesId`
and `Reason` are both set for the five types that take a line back, and `ReversesId` is null for the others.
Trigger: `TR_LedgerEntry_AppendOnly` refuses every UPDATE and DELETE.
Seed data: none.

- `Amount` repeats the amount of its source on purpose: the ledger must stand on its own and stay as it was (FR-FIN-09, FR-FIN-11). The tests of FIN1 prove that the two agree.
- **The balance** is the sum of the lines: above 0 is owed, below 0 is a credit. The page shows the running balance beside every line.
- A due with a waiver is cancelled together with its waiver.

## Changes to existing tables

### aca.Registration (two new columns)

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| SemesterFeeDueId | int | Yes | FK | fin.Due.Id | null when the rate is 0 |
| LateFineDueId | int | Yes | FK | fin.Due.Id | set when late |

New indexes: `UX_Registration_SemesterFeeDueId`, `UX_Registration_LateFineDueId` (each unique, where not null). New check constraint: `CK_Registration_LateFine`: `LateFineDueId IS NULL OR IsLate = 1`.

A registration is confirmed when both dues are Settled and no earlier due is overdue (FR-ACA-08).

### aca.AttendanceStanding (one new column)

| Column | Type | Null | Key | References | Notes |
|---|---|---|---|---|---|
| FineDueId | int | Yes | FK | fin.Due.Id | the non-collegiate fine |

New index: `UX_AttendanceStanding_FineDueId` (unique, where not null). New check constraint: `CK_AttendanceStanding_Fine`: `FineDueId IS NULL OR Standing = 'NonCollegiate'`.

### sec.ImportBatch (one new value)

`CK_ImportBatch_ImportType` also accepts `GatewaySettlement`, the settlement file of a gateway (FR-FIN-13). No column and no row changes.

## Permissions (seed of sec.Permission and sec.RolePermission)

| Permission | Allowed roles |
|---|---|
| FIN.FeeRate.View | Accountant, Registrar |
| FIN.FeeRate.Manage | Accountant |
| FIN.Ledger.View | Accountant |
| FIN.Due.View (dues and defaulters) | Accountant, DepartmentChairman |
| FIN.Due.Export (export) | Accountant, DepartmentChairman |
| FIN.BankDeposit.Record | Accountant |
| FIN.Payment.Reverse | Accountant |
| FIN.Gateway.Reconcile (import settlements, end a mismatch) | Accountant |
| FIN.Refund.Manage | Accountant |
| FIN.Waiver.View | Accountant, Registrar |
| FIN.Waiver.Manage | Accountant |
| FIN.Report.View | Accountant |
| FIN.Report.Export (export) | Accountant |

- A Chairman sees only the students of the own department (SR-04), with name, dues and dates, and no payments.
- A student or applicant sees and pays only the own dues, without a permission.
- The permissions that change fees, payments, refunds and waivers are marked sensitive, so that they ask for the second sign-in step (Q-29 decides which are).

## Audit log (FR-SEC-07)

Changes to all tables except GatewayCallback go to the audit log with the old and new values. `Refund.AccountReference` is logged as "changed" without the value. The dues that a background job makes for a whole semester are one entry per run. No message
names an amount (NFR-PRV-04).

## Relationships

The `CreatedBy` and `UpdatedBy` links are left out.

```mermaid
erDiagram
    FeeType ||--o{ FeeRate : "costs"
    Department |o--o{ FeeRate : "in"
    ApprovalRecord |o--o{ FeeRate : authorises
    FeeRate |o--o| FeeRate : replaces

    Student ||--|| LedgerAccount : owns
    LedgerAccount ||--o{ Due : owes
    FeeType ||--o{ Due : "is of"
    AcademicTerm |o--o{ Due : "belongs to"
    Due ||--o{ DueLine : "made of"
    FeeRate ||--o{ DueLine : "charged by"
    LedgerAccount ||--o{ Waiver : gets
    AcademicTerm ||--o{ Waiver : "for"
    Due |o--o{ Waiver : "reduced by"
    ApprovalRecord ||--o{ Waiver : authorises

    LedgerAccount ||--o{ GatewayPayment : starts
    GatewayPayment ||--o{ GatewayPaymentDue : chooses
    Due ||--o{ GatewayPaymentDue : "chosen in"
    GatewayPayment |o--o{ GatewayCallback : "told by"
    ImportBatch ||--o{ GatewaySettlementLine : brings

    LedgerAccount ||--o{ Payment : pays
    GatewayPayment |o--o| Payment : becomes
    Payment ||--o{ PaymentAllocation : settles
    Due ||--o{ PaymentAllocation : "settled by"
    Payment ||--|| Receipt : "proved by"
    Receipt ||--o{ ReceiptLine : says
    Payment ||--o{ Refund : "returned by"
    ApprovalRecord ||--o{ Refund : authorises

    LedgerAccount ||--o{ LedgerEntry : "is written in"
    Due |o--o{ LedgerEntry : "booked as"
    Payment |o--o{ LedgerEntry : "booked as"
    Waiver |o--o{ LedgerEntry : "booked as"
    Refund |o--o{ LedgerEntry : "booked as"
    LedgerEntry |o--o{ LedgerEntry : reverses

    Due |o--o| Registration : "semester fee, late fine"
    Due |o--o| AttendanceStanding : "fine"
```

## Coverage

| Requirement | Served by |
|---|---|
| FR-FIN-01, BR-37, Section 13 | FeeType, FeeRate with the approval of the Syndicate |
| FR-FIN-02 | FeeRate.FromAdmissionYear with the current batch |
| FR-FIN-03 | Due and DueLine; registration and attendance here, the others through the due columns of EXM1, STU2 and ADM1 |
| FR-FIN-04 | Student.Status (STU1); Due.Status Cancelled with its ledger line |
| FR-FIN-05, SR-19, NFR-INT-01 to NFR-INT-04, NFR-INT-06 | GatewayPayment, GatewayCallback, `UX_Payment_GatewayPaymentId` |
| FR-FIN-06, BR-39 | Payment with the channel BankBooth; no cash |
| FR-FIN-07 | Receipt, ReceiptLine |
| FR-FIN-08, NFR-INT-05 | GatewayPaymentDue, PaymentAllocation; the status Mismatch |
| FR-FIN-09 | LedgerAccount, LedgerEntry; the applicant with ADM1 |
| FR-FIN-10 | Due.DueDate and Status; computed |
| FR-FIN-11, BR-42 | the append-only ledger, the reversal columns of Payment |
| FR-FIN-12, BR-40 | Refund with its ledger lines |
| FR-FIN-13 | GatewaySettlementLine, GatewayPayment |
| FR-FIN-14 | the LateFine due of the late registration; the late entry form with EXM1 |
| FR-FIN-15 | Waiver |
| FR-FIN-16, Section 12.1 | collection: Payment, PaymentAllocation, Due.FeeTypeId; dues and defaulters: Due with the student's section; reconciliation: as FR-FIN-13, with Refund; waivers: Waiver |
| FR-FIN-17 | GatewayPayment.ServiceCharge |
| FR-SEC-14 (opening balances) | a Due of the type OpeningBalance with its ImportBatchId |
| FR-STU-19 (accounts clearance) | no Due with the status Open |
| Section 12.2 | the events DueCreated, DueDateNear, PaymentReceived and RefundRecorded of SEC1 |
| UI-27, UI-33 | Due, Payment and GatewayPayment |
| Section 11.1 | the 8 finance entities; "gateway callback" is GatewayCallback with GatewayPayment |

## Open points for the product owner

Approving FIN1 accepts the proposed answers below, unless you write otherwise in the Notes column.

1. **Rates per batch.** FR-FIN-02 speaks of "the rates of the batch". Proposed: each rate names the first batch it is for and the semester from which it applies. A general increase is one row per department; a batch with its own rate keeps it
   until that rate is changed.
2. **The examination fee "may differ by course type"** (Q-78). Proposed: one amount per semester, as in Q-03. If the Syndicate sets amounts by course type, each course on the entry form is charged by its type and the sum is one due.
3. **Due dates that the calendar does not have** (Q-79). Proposed: the days in the table of `fin.FeeType`, which the Accountant can change.
4. **Unpaid requests** (Q-79). A forgotten transcript request must not block a student's registration as an overdue due. Proposed: an unpaid request (transcript, certificate, ID card, re-scrutiny) is cancelled with its due when the due date passes.
5. **More money than owed** (Q-80), for example a due that was paid twice. Proposed: the money is recorded and stays as a credit in the ledger. The Accountant uses it for an open due that it covers in full, or refunds it with an approval. It is never used by itself. The same holds for the credit that a waiver after the payment leaves, and for a paid due that is cancelled.
6. **One bank slip, one student.** Proposed: a deposit is for the dues of one student. The page warns when it does not equal their sum, but records it, with the rest as a credit.
7. **Receipt numbers.** The form is not stated. Proposed: `R-2027-000001`, counted per calendar year.
8. **Gateway.** bKash is likely (Q-01) but not decided. The tables hold for any gateway; only the list of `Gateway` values grows. Until then the fake adapter is used, which refuses to run on a live system.
9. **Who sees what** is only partly stated. Proposed: the permissions above.
10. **Taking back a waiver.** Proposed: the student owes that part again, with a new due date that the Accountant enters. A due that is cancelled also ends its waiver.
11. **Order of the work.** Proposed: approve ACA2 and FIN1 together, because a registration can be confirmed only with both.
