using PermissionCodes = UA.Framework.Security.Permissions;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>Reference rows of FAC1 and FAC2. IDs follow the position in the lists: add new rows at the end and never reorder.</summary>
internal static class FacultySeed
{
    /// <summary>The offices that Sections 2.3 and 3 name (FAC1, open point 2).</summary>
    private static readonly (string Code, string Name)[] OfficeRows =
    [
        ("REG", "Registrar's Office"),
        ("COE", "Office of the Controller of Examinations"),
        ("ACC", "Accounts Office"),
        ("LIB", "Library"),
        ("HALL", "Residential Halls"),
        ("IT", "IT Office")
    ];

    /// <summary>"Permissions" of FAC1 and FAC2. IDs from 201.</summary>
    private static readonly (string Code, string Name, string[] Roles)[] PermissionRows =
    [
        (PermissionCodes.ProfileView, "See faculty, staff and external examiner profiles",
        [
            RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.DepartmentChairman,
            RoleCodes.DepartmentCoordinator, RoleCodes.SystemAdministrator
        ]),
        (PermissionCodes.FacultyManage, "Keep faculty profiles", [RoleCodes.Registrar, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.StaffManage, "Keep staff profiles", [RoleCodes.Registrar]),
        (PermissionCodes.OfficeManage, "Keep the list of offices", [RoleCodes.Registrar]),
        (PermissionCodes.ExternalManage, "Keep external examiners", [RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff]),

        // FAC2
        (PermissionCodes.OfferingTeacherManage, "Assign teachers to offerings", [RoleCodes.DepartmentCoordinator, RoleCodes.DepartmentChairman]),
        (PermissionCodes.MentorManage, "Assign mentors to sections", [RoleCodes.DepartmentCoordinator, RoleCodes.DepartmentChairman]),
        (PermissionCodes.OwnOfferingView, "See the own offerings and class lists", [RoleCodes.Teacher]),
        (PermissionCodes.OwnSectionView, "See the section that one mentors", [RoleCodes.Mentor]),
        (PermissionCodes.LoadView, "See the teaching load", [RoleCodes.Registrar, RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.LoadExport, "Export the teaching load", [RoleCodes.Registrar, RoleCodes.DepartmentChairman])
    ];

    private const int FirstPermissionId = 201;

    public static object[] Offices { get; } = OfficeRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.Name,
        IsActive = true,
        SeedDefaults.CreatedAt
    }).ToArray();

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
