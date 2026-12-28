using PermissionCodes = UA.Framework.Security.Permissions;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>Reference rows of STU1. IDs follow the position in the list: add new rows at the end and never reorder.</summary>
internal static class StudentsSeed
{
    /// <summary>STU1, "Permissions". IDs from 301.</summary>
    private static readonly (string Code, string Name, bool IsExport, string[] Roles)[] PermissionRows =
    [
        (PermissionCodes.StudentView, "See the list of students", false,
        [
            RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.DepartmentChairman,
            RoleCodes.DepartmentCoordinator, RoleCodes.Accountant
        ]),
        (PermissionCodes.StudentPersonalDataView, "See the personal data of students", false,
            [RoleCodes.Registrar, RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.StudentExport, "Export the list of students", true, [RoleCodes.Registrar, RoleCodes.DepartmentChairman]),
        (PermissionCodes.StudentEdit, "Change student records", false, [RoleCodes.Registrar]),
        (PermissionCodes.StudentIdentityNumberView, "See the NID or birth registration number of students", false, [RoleCodes.Registrar]),
        (PermissionCodes.StudentStatusChange, "Change the status of students", false,
            [RoleCodes.Registrar, RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.StudentSectionChange, "Move students to another section", false, [RoleCodes.DepartmentCoordinator])
    ];

    private const int FirstPermissionId = 301;

    public static object[] Permissions { get; } = PermissionRows.Select((row, index) => (object)new
    {
        Id = FirstPermissionId + index,
        row.Code,
        row.Name,
        row.IsExport,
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
