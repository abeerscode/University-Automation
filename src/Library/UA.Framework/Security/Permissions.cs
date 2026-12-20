namespace UA.Framework.Security;

/// <summary>The actions of the permission matrix (FR-SEC-03). The codes match the rows of sec.Permission.</summary>
public static class Permissions
{
    public const string UserView = "SEC.User.View";
    public const string UserManage = "SEC.User.Manage";
    public const string PermissionManage = "SEC.Permission.Manage";
    public const string ActingAppointmentManage = "SEC.ActingAppointment.Manage";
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

    public static IReadOnlyList<string> All { get; } =
    [
        UserView, UserManage, PermissionManage, ActingAppointmentManage, AuditView, AuditExport, ParameterView,
        ParameterManage, ApprovalView, ApprovalRecord, NoticeEdit, NoticeApprove, DashboardView, TemplateManage,
        ImportRun, BackupView, BackupRun, JobView, IncidentManage
    ];
}
