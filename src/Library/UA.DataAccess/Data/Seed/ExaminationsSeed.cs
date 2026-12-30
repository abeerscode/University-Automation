using PermissionCodes = UA.Framework.Security.Permissions;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>
/// Reference rows of EXM1. The mark schemes came with ACA1. IDs follow the position in the lists: add new rows at the end and
/// never reorder.
/// </summary>
internal static class ExaminationsSeed
{
    private const int DepartmentCount = 4;

    /// <summary>The UGC uniform grading scale (BR-18). The lower bound is included.</summary>
    private static readonly (string Letter, decimal Point, decimal LowerBound)[] GradeRows =
    [
        ("A+", 4.00m, 80m), ("A", 3.75m, 75m), ("A-", 3.50m, 70m), ("B+", 3.25m, 65m), ("B", 3.00m, 60m),
        ("B-", 2.75m, 55m), ("C+", 2.50m, 50m), ("C", 2.25m, 45m), ("D", 2.00m, 40m), ("F", 0.00m, 0m)
    ];

    /// <summary>EXM1, "Permissions". IDs from 501.</summary>
    private static readonly (string Code, string Name, string[] Roles)[] PermissionRows =
    [
        (PermissionCodes.GradingScaleManage, "Change the grading scale", [RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.ExamEventManage, "Create examinations", [RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.ExamScheduleManage, "Prepare the exam routine, halls, seats and invigilators",
            [RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff]),
        (PermissionCodes.ExamSchedulePublish, "Publish the exam routine and seat plan", [RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.ExamScheduleView, "See exam routines and seat plans",
        [
            RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.Registrar,
            RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator
        ]),
        (PermissionCodes.ExamCommitteeManage, "Record examination committees", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.ExamCommitteeView, "See examination committees",
            [RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.ExamDutyAssign, "Assign setters, examiners and tabulators", [RoleCodes.ExaminationCommitteeChairman]),
        (PermissionCodes.ExamEntryView, "See exam entry forms and admit cards",
            [RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.ExamAttendanceRecord, "Record the attendance at examinations", [RoleCodes.ExamOfficeStaff]),
        (PermissionCodes.InCourseMarkEnter, "Enter in-course marks", [RoleCodes.Teacher]),
        (PermissionCodes.MakeUpTestRequest, "Enter requests for make-up tests", [RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.MakeUpTestApprove, "Approve make-up tests", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.ExaminerMarkEnter, "Enter marks as an examiner", [RoleCodes.Examiner, RoleCodes.Teacher]),
        (PermissionCodes.TabulationCheck, "Check results as a tabulator", [RoleCodes.Tabulator]),
        (PermissionCodes.ResultSubmit, "Submit results", [RoleCodes.ExaminationCommitteeChairman]),
        (PermissionCodes.ResultPublish, "Publish results", [RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.ResultCorrect, "Correct published results", [RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.ResultView, "See published results",
        [
            RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.Registrar,
            RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator
        ]),
        (PermissionCodes.ResultExport, "Export results",
            [RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.DepartmentChairman]),
        (PermissionCodes.UnfairMeansRecord, "Record unfair means", [RoleCodes.ExamOfficeStaff, RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.RescrutinyDecide, "Decide on re-scrutiny", [RoleCodes.ExaminationCommitteeChairman]),
        (PermissionCodes.DocumentIssue, "Issue grade sheets, transcripts and certificates", [RoleCodes.ControllerOfExaminations])
    ];

    private const int FirstPermissionId = 501;

    /// <summary>Version 1 for each department, with the ID of the department; from 2000, so that it covers imported results.</summary>
    public static object[] GradingScales { get; } = Enumerable.Range(1, DepartmentCount).Select(department => (object)new
    {
        Id = department,
        DepartmentId = department,
        VersionNo = 1,
        EffectiveFrom = new DateOnly(2000, 1, 1),
        IsCurrent = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    /// <summary>ID = (department - 1) * 10 + position of the grade.</summary>
    public static object[] GradingScaleGrades { get; } = Enumerable.Range(1, DepartmentCount).SelectMany(department =>
        GradeRows.Select((row, position) => (object)new
        {
            Id = (department - 1) * GradeRows.Length + position + 1,
            GradingScaleId = department,
            LetterGrade = row.Letter,
            GradePoint = row.Point,
            row.LowerBound,
            SeedDefaults.CreatedAt
        })).ToArray();

    public static object[] Permissions { get; } = PermissionRows.Select((row, index) => (object)new
    {
        Id = FirstPermissionId + index,
        row.Code,
        row.Name,
        IsExport = row.Code.EndsWith(".Export", StringComparison.Ordinal),
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] RolePermissions { get; } = PermissionRows.SelectMany((row, index) => row.Roles.Select(role => (object)new
    {
        Id = (FirstPermissionId + index) * 100 + AdministrationSeed.RoleId(role),
        RoleId = AdministrationSeed.RoleId(role),
        PermissionId = FirstPermissionId + index,
        IsAllowed = true,
        SeedDefaults.CreatedAt
    })).ToArray();
}
