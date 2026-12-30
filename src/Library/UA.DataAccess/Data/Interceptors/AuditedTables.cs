using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
using UA.Entities.Finance;
using UA.Entities.Students;
using FacultyMember = UA.Entities.Faculty.Faculty;
using UA.Framework.Constants;

namespace UA.DataAccess.Data.Interceptors;

/// <summary>
/// The tables whose changes go to the audit log (FR-SEC-07). Each later schema key adds its own: marks and results,
/// attendance after the edit window, student status, batch and section, readmissions, holds, dues, payments, refunds
/// and waivers.
/// </summary>
internal static class AuditedTables
{
    private static readonly Dictionary<Type, AuditedTable> Tables = new()
    {
        [typeof(UserAccount)] = new(ModuleCodes.Administration)
        {
            WithoutValue =
            [
                nameof(UserAccount.UserName), nameof(UserAccount.DisplayName), nameof(UserAccount.Email),
                nameof(UserAccount.MobileNumber), nameof(UserAccount.PasswordHash)
            ],
            NotLogged =
            [
                nameof(UserAccount.PasswordChangedAt), nameof(UserAccount.FailedSignInCount), nameof(UserAccount.LockedUntil),
                nameof(UserAccount.LastSignInAt), nameof(UserAccount.SecurityStamp)
            ]
        },
        [typeof(Role)] = new(ModuleCodes.Administration),
        [typeof(UserRole)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged = [nameof(UserRole.UserAccountId), nameof(UserRole.RoleId), nameof(UserRole.DepartmentId)]
        },
        [typeof(Permission)] = new(ModuleCodes.Administration),
        [typeof(RolePermission)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged = [nameof(RolePermission.RoleId), nameof(RolePermission.PermissionId)]
        },
        [typeof(ActingAppointment)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged =
            [
                nameof(ActingAppointment.UserAccountId), nameof(ActingAppointment.RoleId), nameof(ActingAppointment.DepartmentId)
            ]
        },
        [typeof(ApprovalRecord)] = new(ModuleCodes.Administration) { AlwaysLogged = [nameof(ApprovalRecord.ReferenceNo)] },
        [typeof(ApprovalRecordDepartment)] = new(ModuleCodes.Administration),
        [typeof(ApprovalRecordRole)] = new(ModuleCodes.Administration),
        [typeof(AppointingAuthority)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged =
            [
                nameof(AppointingAuthority.AppointmentKind), nameof(AppointingAuthority.RoleId), nameof(AppointingAuthority.ApprovingBodyId)
            ]
        },
        [typeof(AppointingAuthorityChange)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged =
            [
                nameof(AppointingAuthorityChange.AppointingAuthorityId), nameof(AppointingAuthorityChange.ChangeType),
                nameof(AppointingAuthorityChange.ApprovalRecordId)
            ]
        },
        [typeof(Notice)] = new(ModuleCodes.Administration),
        [typeof(NoticeVersion)] = new(ModuleCodes.Administration)
        {
            // The text is long, and every version keeps its own (FR-WEB-07).
            WithoutValue = [nameof(NoticeVersion.Body)],
            AlwaysLogged = [nameof(NoticeVersion.NoticeId), nameof(NoticeVersion.VersionNo)]
        },
        [typeof(NotificationTemplate)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged = [nameof(NotificationTemplate.NotificationEventId), nameof(NotificationTemplate.Channel)]
        },
        [typeof(RestoreRun)] = new(ModuleCodes.Administration) { AlwaysLogged = [nameof(RestoreRun.BackupRunId), nameof(RestoreRun.Purpose)] },
        [typeof(ImportBatch)] = new(ModuleCodes.Administration) { AlwaysLogged = [nameof(ImportBatch.ImportType), nameof(ImportBatch.TotalRows)] },
        [typeof(ConfigurationParameter)] = new(ModuleCodes.Administration),
        [typeof(ConfigurationParameterValue)] = new(ModuleCodes.Administration)
        {
            AlwaysLogged =
            [
                nameof(ConfigurationParameterValue.ConfigurationParameterId), nameof(ConfigurationParameterValue.DepartmentId)
            ]
        },

        // ACA1, "Audit log". Draft lines that are removed are not logged; the approval of their version is.
        [typeof(Program)] = new(ModuleCodes.Academics),
        [typeof(Course)] = new(ModuleCodes.Academics),
        [typeof(CurriculumVersion)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CurriculumVersion.ProgramId), nameof(CurriculumVersion.VersionNo)] },
        [typeof(CurriculumCourse)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CurriculumCourse.CurriculumVersionId), nameof(CurriculumCourse.CourseId)] },
        [typeof(ProgramObjective)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ProgramObjective.CurriculumVersionId)] },
        [typeof(ProgramOutcome)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ProgramOutcome.CurriculumVersionId)] },
        [typeof(CourseOutcome)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CourseOutcome.CurriculumCourseId)] },
        [typeof(CourseOutcomeMap)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CourseOutcomeMap.CourseOutcomeId), nameof(CourseOutcomeMap.ProgramOutcomeId)] },
        [typeof(CurriculumEquivalence)] = new(ModuleCodes.Academics)
        {
            AlwaysLogged = [nameof(CurriculumEquivalence.OldCurriculumVersionId), nameof(CurriculumEquivalence.NewCurriculumVersionId)]
        },
        [typeof(CourseEquivalence)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CourseEquivalence.CurriculumEquivalenceId)] },
        [typeof(MarkScheme)] = new(ModuleCodes.Examinations),
        [typeof(MarkSchemeVersion)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(MarkSchemeVersion.MarkSchemeId)] },
        [typeof(MarkSchemeComponent)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(MarkSchemeComponent.MarkSchemeVersionId)] },
        [typeof(AcademicTerm)] = new(ModuleCodes.Academics),
        [typeof(CalendarEvent)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CalendarEvent.AcademicTermId), nameof(CalendarEvent.EventType)] },
        [typeof(WeeklyHoliday)] = new(ModuleCodes.Academics),
        [typeof(Batch)] = new(ModuleCodes.Academics),
        [typeof(Section)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(Section.BatchId)] },
        [typeof(Room)] = new(ModuleCodes.Academics),
        [typeof(Offering)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(Offering.AcademicTermId), nameof(Offering.SectionId)] },

        // ACA2, "Audit log". The first save of a class and the rows of a background job are one entry each: the service says so.
        [typeof(Registration)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(Registration.StudentId), nameof(Registration.AcademicTermId)] },
        [typeof(RegistrationCourse)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(RegistrationCourse.RegistrationId), nameof(RegistrationCourse.OfferingId)] },
        [typeof(ClassPeriodSet)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ClassPeriodSet.DepartmentId), nameof(ClassPeriodSet.VersionNo)] },
        [typeof(ClassPeriod)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ClassPeriod.ClassPeriodSetId)] },
        [typeof(ClassRoutine)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ClassRoutine.AcademicTermId), nameof(ClassRoutine.SectionId)] },
        [typeof(RoutineSlot)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(RoutineSlot.ClassRoutineId), nameof(RoutineSlot.OfferingId)] },
        [typeof(ClassSession)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ClassSession.OfferingId), nameof(ClassSession.ClassDate)] },
        [typeof(AttendanceRecord)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(AttendanceRecord.ClassSessionId), nameof(AttendanceRecord.RegistrationCourseId)] },
        [typeof(ClassSessionCorrection)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ClassSessionCorrection.ClassSessionId)] },
        [typeof(ExcusedAbsence)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(ExcusedAbsence.RegistrationId)] },
        [typeof(AttendanceScale)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(AttendanceScale.DepartmentId), nameof(AttendanceScale.VersionNo)] },
        [typeof(AttendanceScaleBand)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(AttendanceScaleBand.AttendanceScaleId)] },
        [typeof(AttendanceStanding)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(AttendanceStanding.RegistrationId)] },
        [typeof(CourseAttendance)] = new(ModuleCodes.Academics) { AlwaysLogged = [nameof(CourseAttendance.RegistrationCourseId)] },

        // FAC1, "Audit log": the old and new values are logged.
        [typeof(Employee)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(Employee.EmployeeReference)] },
        [typeof(EmployeeStatusHistory)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(EmployeeStatusHistory.EmployeeId)] },
        [typeof(FacultyMember)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(FacultyMember.EmployeeId)] },
        [typeof(FacultyQualification)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(FacultyQualification.FacultyId)] },
        [typeof(Office)] = new(ModuleCodes.Faculty),
        [typeof(Staff)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(Staff.EmployeeId)] },
        [typeof(ExternalExaminer)] = new(ModuleCodes.Faculty),

        // FAC2, "Audit log"
        [typeof(OfferingTeacher)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(OfferingTeacher.OfferingId), nameof(OfferingTeacher.FacultyId)] },
        [typeof(OfferingTeacherDuty)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(OfferingTeacherDuty.OfferingTeacherId), nameof(OfferingTeacherDuty.ComponentType)] },
        [typeof(MentorAssignment)] = new(ModuleCodes.Faculty) { AlwaysLogged = [nameof(MentorAssignment.SectionId), nameof(MentorAssignment.FacultyId)] },

        // STU1, "Audit log": the old and new values are logged, except the encrypted identity number.
        [typeof(Student)] = new(ModuleCodes.Students) { WithoutValue = [nameof(Student.IdentityNumberCiphertext)] },
        [typeof(StudentStatusHistory)] = new(ModuleCodes.Students) { AlwaysLogged = [nameof(StudentStatusHistory.StudentId)] },
        [typeof(StudentPlacement)] = new(ModuleCodes.Students) { AlwaysLogged = [nameof(StudentPlacement.StudentId)] },
        [typeof(StudentPriorExam)] = new(ModuleCodes.Students) { AlwaysLogged = [nameof(StudentPriorExam.StudentId)] },
        [typeof(StudentPriorExamSubject)] = new(ModuleCodes.Students) { AlwaysLogged = [nameof(StudentPriorExamSubject.StudentPriorExamId)] },
        [typeof(StudentDocument)] = new(ModuleCodes.Students) { AlwaysLogged = [nameof(StudentDocument.StudentId)] },
        [typeof(StudentRecordChange)] = new(ModuleCodes.Students) { AlwaysLogged = [nameof(StudentRecordChange.StudentId)] },

        // FIN1, "Audit log". GatewayCallback is a log itself; an account number is never written here.
        [typeof(FeeType)] = new(ModuleCodes.Finance),
        [typeof(FeeRate)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(FeeRate.FeeTypeId), nameof(FeeRate.DepartmentId)] },
        [typeof(LedgerAccount)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(LedgerAccount.StudentId)] },
        [typeof(Due)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(Due.LedgerAccountId), nameof(Due.FeeTypeId)] },
        [typeof(DueLine)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(DueLine.DueId)] },
        [typeof(Waiver)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(Waiver.LedgerAccountId), nameof(Waiver.AcademicTermId)] },
        [typeof(GatewayPayment)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(GatewayPayment.LedgerAccountId), nameof(GatewayPayment.OrderNo)] },
        [typeof(GatewayPaymentDue)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(GatewayPaymentDue.GatewayPaymentId), nameof(GatewayPaymentDue.DueId)] },
        [typeof(GatewaySettlementLine)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(GatewaySettlementLine.ImportBatchId), nameof(GatewaySettlementLine.TransactionId)] },
        [typeof(Payment)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(Payment.LedgerAccountId)] },
        [typeof(PaymentAllocation)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(PaymentAllocation.PaymentId), nameof(PaymentAllocation.DueId)] },
        [typeof(Receipt)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(Receipt.PaymentId), nameof(Receipt.ReceiptNo)] },
        [typeof(ReceiptLine)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(ReceiptLine.ReceiptId)] },
        [typeof(Refund)] = new(ModuleCodes.Finance) { WithoutValue = [nameof(Refund.AccountReference)], AlwaysLogged = [nameof(Refund.PaymentId)] },
        [typeof(LedgerEntry)] = new(ModuleCodes.Finance) { AlwaysLogged = [nameof(LedgerEntry.LedgerAccountId), nameof(LedgerEntry.EntryType)] },

        // EXM1, "Audit log". The page of the audit log hides the marks from those who may not see them (Q-05, BR-43).
        [typeof(GradingScale)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(GradingScale.DepartmentId), nameof(GradingScale.VersionNo)] },
        [typeof(GradingScaleGrade)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(GradingScaleGrade.GradingScaleId), nameof(GradingScaleGrade.LetterGrade)] },
        [typeof(ExamEvent)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamEvent.Name)] },
        [typeof(ExamCommittee)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamCommittee.BatchId), nameof(ExamCommittee.AcademicTermId)] },
        [typeof(ExamCommitteeMember)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamCommitteeMember.ExamCommitteeId), nameof(ExamCommitteeMember.MemberRole)] },
        [typeof(ExamCourse)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamCourse.ExamEventId), nameof(ExamCourse.CurriculumCourseId)] },
        [typeof(ExamDuty)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamDuty.ExamCommitteeId), nameof(ExamDuty.DutyType)] },
        [typeof(ExamEntryForm)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamEntryForm.ExamEventId), nameof(ExamEntryForm.StudentId)] },
        [typeof(ExamEntryCourse)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamEntryCourse.ExamEntryFormId), nameof(ExamEntryCourse.ExamCourseId)] },
        [typeof(ExamBar)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamBar.StudentId), nameof(ExamBar.ExamEventId)] },
        [typeof(AdmitCard)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(AdmitCard.ExamEntryFormId), nameof(AdmitCard.CardNo)] },
        [typeof(ExamSlot)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamSlot.ExamEventId), nameof(ExamSlot.ExamDate)] },
        [typeof(ExamSitting)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamSitting.ExamSlotId), nameof(ExamSitting.ExamCourseId)] },
        [typeof(ExamHall)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExamHall.ExamSlotId), nameof(ExamHall.RoomId)] },
        [typeof(SeatAllocation)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(SeatAllocation.ExamEntryCourseId)] },
        [typeof(InvigilationDuty)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(InvigilationDuty.ExamHallId), nameof(InvigilationDuty.FacultyId)] },
        [typeof(InCourseAssessment)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(InCourseAssessment.OfferingId), nameof(InCourseAssessment.ComponentType)] },
        [typeof(InCourseMark)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(InCourseMark.InCourseAssessmentId), nameof(InCourseMark.StudentId)] },
        [typeof(MakeUpTest)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(MakeUpTest.InCourseAssessmentId), nameof(MakeUpTest.StudentId)] },
        [typeof(ExaminerMark)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ExaminerMark.ExamEntryCourseId), nameof(ExaminerMark.ExamDutyId)] },
        [typeof(ThirdExaminerCase)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ThirdExaminerCase.ExamEntryCourseId)] },
        [typeof(StudentWorkDuty)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(StudentWorkDuty.StudentId), nameof(StudentWorkDuty.CurriculumCourseId)] },
        [typeof(StudentWorkMark)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(StudentWorkMark.ExamEntryCourseId), nameof(StudentWorkMark.StudentWorkDutyId)] },
        [typeof(ResultSheet)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(ResultSheet.ExamEventId), nameof(ResultSheet.ExamCommitteeId)] },
        [typeof(TabulationCheck)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(TabulationCheck.ResultSheetId), nameof(TabulationCheck.ExamDutyId)] },
        [typeof(MarkQuery)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(MarkQuery.ResultSheetId), nameof(MarkQuery.ExamEntryCourseId)] },
        [typeof(CourseResult)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(CourseResult.StudentId), nameof(CourseResult.CurriculumCourseId)] },
        [typeof(CourseResultComponent)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(CourseResultComponent.CourseResultId), nameof(CourseResultComponent.ComponentType)] },
        [typeof(SemesterResult)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(SemesterResult.StudentId), nameof(SemesterResult.AcademicTermId)] },
        [typeof(CgpaDifference)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(CgpaDifference.StudentId)] },
        [typeof(UnfairMeansCase)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(UnfairMeansCase.ExamEntryCourseId)] },
        [typeof(RescrutinyRequest)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(RescrutinyRequest.CourseResultId)] },
        [typeof(IssuedDocument)] = new(ModuleCodes.Examinations) { NotLogged = [nameof(IssuedDocument.QrToken)], AlwaysLogged = [nameof(IssuedDocument.StudentId), nameof(IssuedDocument.DocumentNo)] },
        [typeof(OutcomeItem)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(OutcomeItem.OfferingId), nameof(OutcomeItem.CourseOutcomeId)] },
        [typeof(OutcomeItemMark)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(OutcomeItemMark.OutcomeItemId), nameof(OutcomeItemMark.StudentId)] },
        [typeof(OutcomeAttainment)] = new(ModuleCodes.Examinations) { AlwaysLogged = [nameof(OutcomeAttainment.OfferingId), nameof(OutcomeAttainment.CourseOutcomeId)] }
    };

    public static AuditedTable? Find(Type entityType) => Tables.GetValueOrDefault(entityType);
}

/// <param name="ModuleCode">Used when the action was not taken on the page of a module.</param>
internal sealed record AuditedTable(string ModuleCode)
{
    /// <summary>
    /// Logged as changed, but without the old and new value: an entry stays for ever, so it must not hold secrets or
    /// personal data that has to be anonymised later (NFR-PRV-02, NFR-PRV-03).
    /// </summary>
    public IReadOnlyCollection<string> WithoutValue { get; init; } = [];

    /// <summary>What the row is about. Logged with every change, also when the field itself stays the same.</summary>
    public IReadOnlyCollection<string> AlwaysLogged { get; init; } = [];

    /// <summary>Bookkeeping that is no sensitive change.</summary>
    public IReadOnlyCollection<string> NotLogged { get; init; } = [];
}
