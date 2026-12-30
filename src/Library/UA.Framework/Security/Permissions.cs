namespace UA.Framework.Security;

/// <summary>The actions of the permission matrix (FR-SEC-03). The codes match the rows of sec.Permission.</summary>
public static class Permissions
{
    public const string UserView = "SEC.User.View";
    public const string UserManage = "SEC.User.Manage";
    public const string PermissionManage = "SEC.Permission.Manage";
    public const string ActingAppointmentManage = "SEC.ActingAppointment.Manage";
    public const string AppointingAuthorityManage = "SEC.AppointingAuthority.Manage";
    public const string AuditView = "SEC.Audit.View";
    public const string AuditExport = "SEC.Audit.Export";
    public const string ParameterView = "SEC.Parameter.View";
    public const string ParameterManage = "SEC.Parameter.Manage";
    public const string ApprovalView = "SEC.Approval.View";
    public const string ApprovalRecord = "SEC.Approval.Record";
    public const string NoticeEdit = "SEC.Notice.Edit";
    public const string NoticeApprove = "SEC.Notice.Approve";
    public const string DashboardView = "SEC.Dashboard.View";
    public const string TemplateManage = "SEC.Template.Manage";
    public const string ImportRun = "SEC.Import.Run";
    public const string BackupView = "SEC.Backup.View";
    public const string BackupRun = "SEC.Backup.Run";
    public const string JobView = "SEC.Job.View";
    public const string IncidentManage = "SEC.Incident.Manage";

    // ACA1
    public const string ProgramManage = "ACA.Program.Manage";
    public const string CurriculumView = "ACA.Curriculum.View";
    public const string CurriculumEdit = "ACA.Curriculum.Edit";
    public const string CurriculumApprove = "ACA.Curriculum.Approve";
    public const string EquivalenceEdit = "ACA.Equivalence.Edit";
    public const string EquivalenceApprove = "ACA.Equivalence.Approve";
    public const string MarkSchemeManage = "ACA.MarkScheme.Manage";
    public const string CalendarManage = "ACA.Calendar.Manage";
    public const string BatchView = "ACA.Batch.View";
    public const string BatchManage = "ACA.Batch.Manage";
    public const string RoomManage = "ACA.Room.Manage";
    public const string OfferingView = "ACA.Offering.View";
    public const string OfferingManage = "ACA.Offering.Manage";

    // ACA2
    public const string RegistrationView = "ACA.Registration.View";
    public const string RegistrationManage = "ACA.Registration.Manage";
    public const string RegistrationExport = "ACA.Registration.Export";
    public const string ClassPeriodManage = "ACA.ClassPeriod.Manage";
    public const string RoutineView = "ACA.Routine.View";
    public const string RoutineManage = "ACA.Routine.Manage";
    public const string RoutineExport = "ACA.Routine.Export";
    public const string AttendanceRecord = "ACA.Attendance.Record";
    public const string AttendanceCorrect = "ACA.Attendance.Correct";
    public const string AttendanceView = "ACA.Attendance.View";
    public const string AttendanceExport = "ACA.Attendance.Export";
    public const string ExcusedAbsenceRequest = "ACA.ExcusedAbsence.Request";
    public const string ExcusedAbsenceApprove = "ACA.ExcusedAbsence.Approve";
    public const string AttendanceScaleManage = "ACA.AttendanceScale.Manage";

    // FAC1
    public const string ProfileView = "FAC.Profile.View";
    public const string FacultyManage = "FAC.Faculty.Manage";
    public const string StaffManage = "FAC.Staff.Manage";
    public const string OfficeManage = "FAC.Office.Manage";
    public const string ExternalManage = "FAC.External.Manage";

    // FAC2
    public const string OfferingTeacherManage = "FAC.OfferingTeacher.Manage";
    public const string MentorManage = "FAC.Mentor.Manage";
    public const string OwnOfferingView = "FAC.OwnOffering.View";
    public const string OwnSectionView = "FAC.OwnSection.View";
    public const string LoadView = "FAC.Load.View";
    public const string LoadExport = "FAC.Load.Export";

    // STU1
    public const string StudentView = "STU.Student.View";
    public const string StudentPersonalDataView = "STU.PersonalData.View";
    public const string StudentExport = "STU.Student.Export";
    public const string StudentEdit = "STU.Student.Edit";
    public const string StudentIdentityNumberView = "STU.IdentityNumber.View";
    public const string StudentStatusChange = "STU.Status.Change";
    public const string StudentSectionChange = "STU.Section.Change";

    // FIN1
    public const string FeeRateView = "FIN.FeeRate.View";
    public const string FeeRateManage = "FIN.FeeRate.Manage";
    public const string LedgerView = "FIN.Ledger.View";
    public const string DueView = "FIN.Due.View";
    public const string DueExport = "FIN.Due.Export";
    public const string BankDepositRecord = "FIN.BankDeposit.Record";
    public const string PaymentReverse = "FIN.Payment.Reverse";
    public const string GatewayReconcile = "FIN.Gateway.Reconcile";
    public const string RefundManage = "FIN.Refund.Manage";
    public const string WaiverView = "FIN.Waiver.View";
    public const string WaiverManage = "FIN.Waiver.Manage";
    public const string FinanceReportView = "FIN.Report.View";
    public const string FinanceReportExport = "FIN.Report.Export";

    // EXM1
    public const string GradingScaleManage = "EXM.Scale.Manage";
    public const string ExamEventManage = "EXM.Event.Manage";
    public const string ExamScheduleManage = "EXM.Schedule.Manage";
    public const string ExamSchedulePublish = "EXM.Schedule.Publish";
    public const string ExamScheduleView = "EXM.Schedule.View";
    public const string ExamCommitteeManage = "EXM.Committee.Manage";
    public const string ExamCommitteeView = "EXM.Committee.View";
    public const string ExamDutyAssign = "EXM.Duty.Assign";
    public const string ExamEntryView = "EXM.Entry.View";
    public const string ExamAttendanceRecord = "EXM.Attendance.Record";
    public const string InCourseMarkEnter = "EXM.InCourseMark.Enter";
    public const string MakeUpTestRequest = "EXM.MakeUpTest.Request";
    public const string MakeUpTestApprove = "EXM.MakeUpTest.Approve";
    public const string ExaminerMarkEnter = "EXM.ExaminerMark.Enter";
    public const string TabulationCheck = "EXM.Tabulation.Check";
    public const string ResultSubmit = "EXM.Result.Submit";
    public const string ResultPublish = "EXM.Result.Publish";
    public const string ResultCorrect = "EXM.Result.Correct";
    public const string ResultView = "EXM.Result.View";
    public const string ResultExport = "EXM.Result.Export";
    public const string UnfairMeansRecord = "EXM.UnfairMeans.Record";
    public const string RescrutinyDecide = "EXM.Rescrutiny.Decide";
    public const string DocumentIssue = "EXM.Document.Issue";

    public static IReadOnlyList<string> All { get; } =
    [
        UserView, UserManage, PermissionManage, ActingAppointmentManage, AppointingAuthorityManage, AuditView, AuditExport,
        ParameterView, ParameterManage, ApprovalView, ApprovalRecord, NoticeEdit, NoticeApprove, DashboardView, TemplateManage,
        ImportRun, BackupView, BackupRun, JobView, IncidentManage,
        ProgramManage, CurriculumView, CurriculumEdit, CurriculumApprove, EquivalenceEdit, EquivalenceApprove,
        MarkSchemeManage, CalendarManage, BatchView, BatchManage, RoomManage, OfferingView, OfferingManage,
        RegistrationView, RegistrationManage, RegistrationExport, ClassPeriodManage, RoutineView, RoutineManage, RoutineExport,
        AttendanceRecord, AttendanceCorrect, AttendanceView, AttendanceExport, ExcusedAbsenceRequest, ExcusedAbsenceApprove,
        AttendanceScaleManage,
        ProfileView, FacultyManage, StaffManage, OfficeManage, ExternalManage,
        OfferingTeacherManage, MentorManage, OwnOfferingView, OwnSectionView, LoadView, LoadExport,
        StudentView, StudentPersonalDataView, StudentExport, StudentEdit, StudentIdentityNumberView, StudentStatusChange,
        StudentSectionChange,
        FeeRateView, FeeRateManage, LedgerView, DueView, DueExport, BankDepositRecord, PaymentReverse, GatewayReconcile, RefundManage,
        WaiverView, WaiverManage, FinanceReportView, FinanceReportExport,
        GradingScaleManage, ExamEventManage, ExamScheduleManage, ExamSchedulePublish, ExamScheduleView, ExamCommitteeManage,
        ExamCommitteeView, ExamDutyAssign, ExamEntryView, ExamAttendanceRecord, InCourseMarkEnter, MakeUpTestRequest,
        MakeUpTestApprove, ExaminerMarkEnter, TabulationCheck, ResultSubmit, ResultPublish, ResultCorrect, ResultView,
        ResultExport, UnfairMeansRecord, RescrutinyDecide, DocumentIssue
    ];
}
