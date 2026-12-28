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

    // FAC1
    public const string ProfileView = "FAC.Profile.View";
    public const string FacultyManage = "FAC.Faculty.Manage";
    public const string StaffManage = "FAC.Staff.Manage";
    public const string OfficeManage = "FAC.Office.Manage";
    public const string ExternalManage = "FAC.External.Manage";

    // STU1
    public const string StudentView = "STU.Student.View";
    public const string StudentPersonalDataView = "STU.PersonalData.View";
    public const string StudentExport = "STU.Student.Export";
    public const string StudentEdit = "STU.Student.Edit";
    public const string StudentIdentityNumberView = "STU.IdentityNumber.View";
    public const string StudentStatusChange = "STU.Status.Change";
    public const string StudentSectionChange = "STU.Section.Change";

    public static IReadOnlyList<string> All { get; } =
    [
        UserView, UserManage, PermissionManage, ActingAppointmentManage, AppointingAuthorityManage, AuditView, AuditExport,
        ParameterView, ParameterManage, ApprovalView, ApprovalRecord, NoticeEdit, NoticeApprove, DashboardView, TemplateManage,
        ImportRun, BackupView, BackupRun, JobView, IncidentManage,
        ProgramManage, CurriculumView, CurriculumEdit, CurriculumApprove, EquivalenceEdit, EquivalenceApprove,
        MarkSchemeManage, CalendarManage, BatchView, BatchManage, RoomManage, OfferingView, OfferingManage,
        ProfileView, FacultyManage, StaffManage, OfficeManage, ExternalManage,
        StudentView, StudentPersonalDataView, StudentExport, StudentEdit, StudentIdentityNumberView, StudentStatusChange,
        StudentSectionChange
    ];
}
