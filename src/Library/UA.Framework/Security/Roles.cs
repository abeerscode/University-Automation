namespace UA.Framework.Security;

/// <summary>The 19 user classes of Section 3 of the specification.</summary>
public static class Roles
{
    /// <summary>Anyone on the public website. Never assigned to an account.</summary>
    public const string Visitor = "Visitor";
    public const string Applicant = "Applicant";
    public const string Student = "Student";
    public const string Teacher = "Teacher";
    public const string Mentor = "Mentor";
    public const string DepartmentChairman = "DepartmentChairman";
    public const string DepartmentCoordinator = "DepartmentCoordinator";
    public const string ExaminationCommitteeChairman = "ExaminationCommitteeChairman";
    public const string ExaminationCommitteeMember = "ExaminationCommitteeMember";
    public const string Examiner = "Examiner";
    public const string Tabulator = "Tabulator";
    public const string ControllerOfExaminations = "ControllerOfExaminations";
    public const string ExamOfficeStaff = "ExamOfficeStaff";
    public const string Registrar = "Registrar";
    public const string AdmissionCommittee = "AdmissionCommittee";
    public const string Accountant = "Accountant";
    public const string ClearanceOfficer = "ClearanceOfficer";
    public const string WebsiteEditor = "WebsiteEditor";
    public const string SystemAdministrator = "SystemAdministrator";

    public static IReadOnlyList<string> All { get; } =
    [
        Visitor, Applicant, Student, Teacher, Mentor, DepartmentChairman, DepartmentCoordinator,
        ExaminationCommitteeChairman, ExaminationCommitteeMember, Examiner, Tabulator,
        ControllerOfExaminations, ExamOfficeStaff, Registrar, AdmissionCommittee, Accountant,
        ClearanceOfficer, WebsiteEditor, SystemAdministrator
    ];
}
