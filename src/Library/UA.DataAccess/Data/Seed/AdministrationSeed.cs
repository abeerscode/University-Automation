using UA.Entities.Administration.Enums;
using BodyCodes = UA.Framework.Constants.ApprovingBodyCodes;
using PermissionCodes = UA.Framework.Security.Permissions;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>
/// Reference rows of the approved SEC1, SEC1a and SEC1c designs. Rows are anonymous objects, because the database fills RowVersion.
/// IDs follow the position in each list: add new rows at the end and never reorder.
/// </summary>
internal static class AdministrationSeed
{
    private static readonly (string Code, string Name, RoleScopeType Scope, RoleGrant Grant, bool Acting, bool Mfa)[] RoleRows =
    [
        (RoleCodes.Applicant, "Applicant", RoleScopeType.OwnData, RoleGrant.Account, false, false),
        (RoleCodes.Student, "Student", RoleScopeType.OwnData, RoleGrant.Account, false, false),
        (RoleCodes.Teacher, "Teacher", RoleScopeType.Assignment, RoleGrant.Administrator, false, false),
        (RoleCodes.Mentor, "Mentor", RoleScopeType.Assignment, RoleGrant.Assignment, false, false),
        (RoleCodes.DepartmentChairman, "Department Chairman", RoleScopeType.Department, RoleGrant.Administrator, true, false),
        (RoleCodes.DepartmentCoordinator, "Department Coordinator", RoleScopeType.Department, RoleGrant.Administrator, false, false),
        (RoleCodes.ExaminationCommitteeChairman, "Examination Committee Chairman", RoleScopeType.Assignment, RoleGrant.Assignment, false, true),
        (RoleCodes.ExaminationCommitteeMember, "Examination Committee Member", RoleScopeType.Assignment, RoleGrant.Assignment, false, false),
        (RoleCodes.Examiner, "Examiner", RoleScopeType.Assignment, RoleGrant.Assignment, false, false),
        (RoleCodes.Tabulator, "Tabulator", RoleScopeType.Assignment, RoleGrant.Assignment, false, false),
        (RoleCodes.ControllerOfExaminations, "Controller of Examinations", RoleScopeType.University, RoleGrant.Administrator, true, true),
        (RoleCodes.ExamOfficeStaff, "Exam Office Staff", RoleScopeType.University, RoleGrant.Administrator, false, false),
        (RoleCodes.Registrar, "Registrar", RoleScopeType.University, RoleGrant.Administrator, true, true),
        (RoleCodes.AdmissionCommittee, "Admission Committee", RoleScopeType.Admission, RoleGrant.Administrator, false, false),
        (RoleCodes.Accountant, "Accountant", RoleScopeType.University, RoleGrant.Administrator, true, true),
        (RoleCodes.ClearanceOfficer, "Clearance Officer", RoleScopeType.Office, RoleGrant.Administrator, false, false),
        (RoleCodes.WebsiteEditor, "Website Editor", RoleScopeType.Assignment, RoleGrant.Administrator, false, false),
        (RoleCodes.SystemAdministrator, "System Administrator", RoleScopeType.Technical, RoleGrant.Administrator, false, true)
    ];

    private static readonly string[] ApprovalRecorders =
    [
        RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff,
        RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator, RoleCodes.Accountant,
        RoleCodes.AdmissionCommittee, RoleCodes.SystemAdministrator
    ];

    private static readonly string[] ParameterOwners =
    [
        RoleCodes.AdmissionCommittee, RoleCodes.Registrar, RoleCodes.DepartmentChairman,
        RoleCodes.ControllerOfExaminations, RoleCodes.Accountant, RoleCodes.SystemAdministrator
    ];

    private static readonly string[] AuditReaders =
    [
        RoleCodes.SystemAdministrator, RoleCodes.Registrar, RoleCodes.ControllerOfExaminations
    ];

    /// <summary>Given only with an approval record (Q-10, SEC1a).</summary>
    private static readonly string[] PrivilegedRoles =
    [
        RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.Accountant, RoleCodes.DepartmentChairman,
        RoleCodes.SystemAdministrator
    ];

    private static readonly string[] Administrators = [RoleCodes.SystemAdministrator];

    private static readonly (string Code, string Name, bool IsExport, string[] Roles)[] PermissionRows =
    [
        (PermissionCodes.UserView, "See user accounts", false, Administrators),
        (PermissionCodes.UserManage, "Create and change user accounts and roles", false, Administrators),
        (PermissionCodes.PermissionManage, "Change the permission matrix", false, Administrators),
        (PermissionCodes.ActingAppointmentManage, "Record acting appointments", false, Administrators),
        (PermissionCodes.AuditView, "Read the audit log", false, AuditReaders),
        (PermissionCodes.AuditExport, "Export the audit log", true, AuditReaders),
        (PermissionCodes.ParameterView, "See configuration parameters", false, ParameterOwners),
        (PermissionCodes.ParameterManage, "Change the configuration parameters of the own role", false, ParameterOwners),
        (PermissionCodes.ApprovalView, "See approval records", false, ApprovalRecorders),
        (PermissionCodes.ApprovalRecord, "Record approvals", false, ApprovalRecorders),
        (PermissionCodes.NoticeEdit, "Write and change notices", false,
        [
            RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.AdmissionCommittee,
            RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator, RoleCodes.WebsiteEditor
        ]),
        (PermissionCodes.NoticeApprove, "Approve notices written by others", false,
        [
            RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.DepartmentChairman
        ]),
        (PermissionCodes.DashboardView, "See the dashboards", false,
        [
            RoleCodes.Registrar, RoleCodes.ControllerOfExaminations,
            RoleCodes.DepartmentChairman, RoleCodes.Accountant
        ]),
        (PermissionCodes.TemplateManage, "Change notification templates", false, Administrators),
        (PermissionCodes.ImportRun, "Run data imports", false, Administrators),
        (PermissionCodes.BackupView, "See the backup status", false, Administrators),
        (PermissionCodes.BackupRun, "Run backups and restores", false, Administrators),
        (PermissionCodes.JobView, "See the background jobs of every user", false, Administrators),
        (PermissionCodes.IncidentManage, "Handle security incidents", false, Administrators),
        (PermissionCodes.AppointingAuthorityManage, "Propose, confirm and withdraw changes to who may order appointments", false, Administrators)
    ];

    private static readonly (string Code, string Name, bool IsDepartmental, string? OfficeRole)[] ApprovingBodyRows =
    [
        (BodyCodes.Syndicate, "Syndicate", false, null),
        (AcademicCouncil, "Academic Council", false, null),
        (BodyCodes.Registrar, "Registrar", false, RoleCodes.Registrar),
        (BodyCodes.ControllerOfExaminations, "Controller of Examinations", false, RoleCodes.ControllerOfExaminations),
        ("ADC", "Admission Committee", false, null),
        ("UMC", "Unfair Means Committee", false, null),
        (BodyCodes.AccountsOffice, "Accounts Office", false, RoleCodes.Accountant),
        (BodyCodes.DepartmentChairman, "Department Chairman", true, RoleCodes.DepartmentChairman),
        ("ACOM", "Academic Committee", true, null),
        ("EXC", "Examination Committee", true, null)
    ];

    /// <summary>The first list of who may order which appointment: acting from Q-19, permanent from SEC1a and Q-23 (SEC1c).</summary>
    private static readonly (AppointmentKind Kind, string Role, string Body)[] AppointingAuthorityRows =
    [
        (AppointmentKind.Acting, RoleCodes.Registrar, BodyCodes.Syndicate),
        (AppointmentKind.Acting, RoleCodes.ControllerOfExaminations, BodyCodes.Syndicate),
        (AppointmentKind.Acting, RoleCodes.Accountant, BodyCodes.Syndicate),
        (AppointmentKind.Acting, RoleCodes.Accountant, BodyCodes.Registrar),
        (AppointmentKind.Acting, RoleCodes.DepartmentChairman, BodyCodes.Syndicate),
        (AppointmentKind.Acting, RoleCodes.DepartmentChairman, BodyCodes.Registrar),
        (AppointmentKind.Permanent, RoleCodes.Registrar, BodyCodes.Syndicate),
        (AppointmentKind.Permanent, RoleCodes.ControllerOfExaminations, BodyCodes.Syndicate),
        (AppointmentKind.Permanent, RoleCodes.Accountant, BodyCodes.Syndicate),
        (AppointmentKind.Permanent, RoleCodes.Accountant, BodyCodes.Registrar),
        (AppointmentKind.Permanent, RoleCodes.DepartmentChairman, BodyCodes.Syndicate),
        (AppointmentKind.Permanent, RoleCodes.DepartmentChairman, BodyCodes.Registrar),
        (AppointmentKind.Permanent, RoleCodes.SystemAdministrator, BodyCodes.Syndicate),
        (AppointmentKind.Permanent, RoleCodes.SystemAdministrator, BodyCodes.Registrar)
    ];

    private static readonly (string Code, string Name)[] ApprovalTypeRows =
    [
        ("ACT", "Acting appointment"),
        ("PAR", "Parameter change"),
        ("CUR", "Curriculum version"),
        ("EQV", "Course equivalence"),
        ("ADEQ", "Admission equivalence"),
        ("SECT", "Section change"),
        ("EXA", "Excused absence"),
        ("MKUP", "Make-up test"),
        ("STAT", "Student status change"),
        ("RECO", "Student record change"),
        ("READ", "Readmission"),
        ("COMM", "Examination Committee"),
        ("CORR", "Result correction"),
        ("UFM", "Unfair means decision"),
        ("FEE", "Fee approval"),
        ("REF", "Refund"),
        ("WAIV", "Free studentship"),
        ("CONF", "Degree conferment"),
        ("ORD", "Other order"),
        ("ROLE", "Role assignment"),
        ("AUTH", "Appointing authority")
    ];

    private const string Pdf = "application/pdf";
    private const string Jpeg = "image/jpeg";
    private const string Png = "image/png";
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string Csv = "text/csv";

    private static readonly (string Code, string Name, int MaxSizeKb, string[] ContentTypes)[] DocumentCategoryRows =
    [
        ("Photo", "Photo", 500, [Jpeg, Png]),
        ("Signature", "Signature", 200, [Jpeg, Png]),
        ("ApprovalScan", "Scanned approval", 5 * 1024, [Pdf, Jpeg, Png]),
        ("CertificateScan", "Certificate or grade sheet", 5 * 1024, [Pdf, Jpeg, Png]),
        ("MedicalCertificate", "Medical certificate", 5 * 1024, [Pdf, Jpeg, Png]),
        ("ImportFile", "Import file", 20 * 1024, [Xlsx, Csv]),
        ("GeneratedReport", "Generated report", 100 * 1024, [Pdf, Xlsx, Csv])
    ];

    /// <summary>The body whose approval some parameters need.</summary>
    public const string AcademicCouncil = "AC";

    public static object[] Roles { get; } = RoleRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        ScopeType = row.Scope,
        GrantedThrough = row.Grant,
        CanBeActing = row.Acting,
        RequiresMfa = row.Mfa,
        NeedsAuthorization = PrivilegedRoles.Contains(row.Code),
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] Permissions { get; } = PermissionRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        row.IsExport,
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] RolePermissions { get; } = PermissionRows.SelectMany((row, index) => row.Roles.Select(role => (object)new
    {
        Id = (index + 1) * 100 + RoleId(role),
        RoleId = RoleId(role),
        PermissionId = index + 1,
        IsAllowed = true,
        SeedDefaults.CreatedAt
    })).ToArray();

    public static object[] ApprovingBodies { get; } = ApprovingBodyRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        row.IsDepartmental,
        OfficeRoleId = row.OfficeRole is null ? (int?)null : RoleId(row.OfficeRole),
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] AppointingAuthorities { get; } = AppointingAuthorityRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        AppointmentKind = row.Kind,
        RoleId = RoleId(row.Role),
        ApprovingBodyId = ApprovingBodyId(row.Body),
        Status = AppointingAuthorityStatus.InForce,
        InForceFrom = (DateTimeOffset?)SeedDefaults.CreatedAt,
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] ApprovalTypes { get; } = ApprovalTypeRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        IsActive = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] DocumentCategories { get; } = DocumentCategoryRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        row.MaxSizeKb,
        IsPersonalData = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] DocumentCategoryFileTypes { get; } = DocumentCategoryRows.SelectMany((row, index) =>
        row.ContentTypes.Select((contentType, position) => (object)new
        {
            Id = (index + 1) * 10 + position + 1,
            DocumentCategoryId = index + 1,
            ContentType = contentType,
            IsAllowed = true,
            SeedDefaults.CreatedAt
        })).ToArray();

    public static int RoleId(string code) => Position(RoleRows.Select(row => row.Code), code);

    public static int ApprovingBodyId(string code) => Position(ApprovingBodyRows.Select(row => row.Code), code);

    private static int Position(IEnumerable<string> codes, string code)
    {
        var index = codes.ToList().IndexOf(code);
        return index >= 0 ? index + 1 : throw new ArgumentException($"No seed row has the code '{code}'.", nameof(code));
    }
}
