using UA.Entities.Academics.Enums;
using UA.Entities.Examinations.Enums;
using PermissionCodes = UA.Framework.Security.Permissions;
using RoleCodes = UA.Framework.Security.Roles;

namespace UA.DataAccess.Data.Seed;

/// <summary>
/// Reference rows of SEC1 (departments) and ACA1 (programs, mark schemes, weekly holidays, permissions)
/// and ACA2 (class periods, attendance scales, permissions). IDs follow the
/// position in the lists: add new rows at the end and never reorder.
/// </summary>
internal static class AcademicsSeed
{
    /// <summary>Early enough to cover the batches imported at go-live.</summary>
    private static readonly DateOnly SeedEffectiveFrom = new(2000, 1, 1);

    private static readonly (string Code, string IdCode, string Name)[] DepartmentRows =
    [
        ("CSE", "01", "Computer Science and Engineering"),
        ("BBA", "02", "Business Administration"),
        ("CIVIL", "03", "Civil Engineering"),
        ("ENG", "04", "English")
    ];

    /// <summary>One program per department, in the order of the departments (Section 2.1, ACA1 open point 1).</summary>
    private static readonly (string Code, string Name)[] ProgramRows =
    [
        ("BSC-CSE", "B.Sc. (Engg.) in CSE"),
        ("BBA", "Bachelor of Business Administration (BBA)"),
        ("BSC-CIVIL", "B.Sc. (Engg.) in Civil Engineering"),
        ("BA-ENG", "B.A. (Honours) in English")
    ];

    /// <summary>
    /// Version 1 of the scheme of each course type: BR-13 (theory), BR-14 (sessional), BR-15 (viva voce). The project,
    /// thesis and internship marks are the proposal of ACA1, open point 3.
    /// </summary>
    private static readonly (CourseType Type, string Name, (MarkComponentType Type, decimal Max)[] Components)[] SchemeRows =
    [
        (CourseType.Theory, "Theory",
            [(MarkComponentType.Attendance, 10m), (MarkComponentType.ContinuousAssessment, 30m), (MarkComponentType.SemesterFinal, 60m)]),
        (CourseType.Sessional, "Sessional",
            [(MarkComponentType.Attendance, 10m), (MarkComponentType.LabPerformance, 40m), (MarkComponentType.FinalLabTest, 30m), (MarkComponentType.VivaVoce, 20m)]),
        (CourseType.ProjectThesis, "Project or thesis", [(MarkComponentType.Report, 70m), (MarkComponentType.Presentation, 30m)]),
        (CourseType.Internship, "Internship", [(MarkComponentType.Report, 60m), (MarkComponentType.Presentation, 40m)]),
        (CourseType.VivaVoce, "Viva voce", [(MarkComponentType.VivaVoce, 100m)])
    ];

    private static readonly string[] Registrar = [RoleCodes.Registrar];

    private static readonly string[] AcademicReaders =
    [
        RoleCodes.Registrar, RoleCodes.ControllerOfExaminations, RoleCodes.ExamOfficeStaff, RoleCodes.DepartmentChairman,
        RoleCodes.DepartmentCoordinator
    ];

    /// <summary>"Permissions" of ACA1 and ACA2. IDs from 101, so that SEC keeps the low ones.</summary>
    private static readonly (string Code, string Name, string[] Roles)[] PermissionRows =
    [
        (PermissionCodes.ProgramManage, "Maintain programs", Registrar),
        (PermissionCodes.CurriculumView, "See curricula", AcademicReaders),
        (PermissionCodes.CurriculumEdit, "Write and change draft curricula", [RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.CurriculumApprove, "Record the Academic Council's approval of a curriculum", Registrar),
        (PermissionCodes.EquivalenceEdit, "Write and change draft equivalence tables", [RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.EquivalenceApprove, "Approve equivalence tables", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.MarkSchemeManage, "Change mark schemes", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.CalendarManage, "Set the academic calendar", Registrar),
        (PermissionCodes.BatchView, "See batches and sections", AcademicReaders),
        (PermissionCodes.BatchManage, "Make batches and sections", Registrar),
        (PermissionCodes.RoomManage, "Maintain rooms", Registrar),
        (PermissionCodes.OfferingView, "See offerings", AcademicReaders),
        (PermissionCodes.OfferingManage, "Generate and change offerings", [RoleCodes.DepartmentCoordinator, RoleCodes.DepartmentChairman]),

        // ACA2
        (PermissionCodes.RegistrationView, "See registrations", AcademicReaders),
        (PermissionCodes.RegistrationManage, "Start the opening of the registrations again", Registrar),
        (PermissionCodes.RegistrationExport, "Export registration lists", [RoleCodes.Registrar, RoleCodes.DepartmentChairman]),
        (PermissionCodes.ClassPeriodManage, "Set the class periods", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.RoutineView, "See class routines", [RoleCodes.Registrar, RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator, RoleCodes.Teacher]),
        (PermissionCodes.RoutineManage, "Write and publish class routines", [RoleCodes.DepartmentCoordinator, RoleCodes.DepartmentChairman]),
        (PermissionCodes.RoutineExport, "Export class routines", [RoleCodes.DepartmentChairman, RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.AttendanceRecord, "Record the attendance of the own classes", [RoleCodes.Teacher]),
        (PermissionCodes.AttendanceCorrect, "Correct attendance after the 3 days", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.AttendanceView, "See attendance and standing", AcademicReaders),
        (PermissionCodes.AttendanceExport, "Export attendance lists", [RoleCodes.DepartmentChairman, RoleCodes.ControllerOfExaminations]),
        (PermissionCodes.ExcusedAbsenceRequest, "Enter requests for excused absence", [RoleCodes.DepartmentCoordinator]),
        (PermissionCodes.ExcusedAbsenceApprove, "Approve excused absence", [RoleCodes.DepartmentChairman]),
        (PermissionCodes.AttendanceScaleManage, "Change the attendance scale", [RoleCodes.DepartmentChairman])
    ];

    private const int FirstPermissionId = 101;

    /// <summary>ACA2, open point 5: eight theory periods of 60 minutes and five sessional ones of 90 (BR-06).</summary>
    private static readonly (ClassPeriodType Type, byte No, TimeOnly Start)[] PeriodRows =
    [
        (ClassPeriodType.Theory, 1, new(8, 0)), (ClassPeriodType.Theory, 2, new(9, 0)), (ClassPeriodType.Theory, 3, new(10, 0)),
        (ClassPeriodType.Theory, 4, new(11, 0)), (ClassPeriodType.Theory, 5, new(12, 0)), (ClassPeriodType.Theory, 6, new(14, 0)),
        (ClassPeriodType.Theory, 7, new(15, 0)), (ClassPeriodType.Theory, 8, new(16, 0)),
        (ClassPeriodType.Sessional, 1, new(8, 0)), (ClassPeriodType.Sessional, 2, new(9, 30)), (ClassPeriodType.Sessional, 3, new(11, 0)),
        (ClassPeriodType.Sessional, 4, new(14, 0)), (ClassPeriodType.Sessional, 5, new(15, 30))
    ];

    /// <summary>The bands of BR-12.</summary>
    private static readonly (decimal LowerBound, decimal Marks)[] BandRows =
        [(90m, 10m), (85m, 9m), (80m, 8m), (75m, 7m), (70m, 6m), (65m, 5m), (60m, 4m), (0m, 0m)];

    /// <summary>The four departments of Section 2.1.</summary>
    public static object[] Departments { get; } = DepartmentRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        row.Code,
        row.IdCode,
        row.Name,
        IsActive = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    public static object[] Programs { get; } = ProgramRows.Select((row, index) => (object)new
    {
        Id = index + 1,
        DepartmentId = index + 1,
        row.Code,
        row.Name,
        IsActive = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    /// <summary>One scheme per department and course type: ID = (department - 1) * 5 + position of the type.</summary>
    public static object[] MarkSchemes { get; } = DepartmentRows.SelectMany((_, department) => SchemeRows.Select((row, position) => (object)new
    {
        Id = SchemeId(department, position),
        DepartmentId = department + 1,
        CourseType = row.Type,
        row.Name,
        IsActive = true,
        SeedDefaults.CreatedAt
    })).ToArray();

    /// <summary>Version 1 of each scheme, with the ID of its scheme, effective from 2000 so that it covers imported batches.</summary>
    public static object[] MarkSchemeVersions { get; } = DepartmentRows.SelectMany((_, department) => SchemeRows.Select((_, position) => (object)new
    {
        Id = SchemeId(department, position),
        MarkSchemeId = SchemeId(department, position),
        VersionNo = 1,
        EffectiveFrom = SeedEffectiveFrom,
        IsCurrent = true,
        SeedDefaults.CreatedAt
    })).ToArray();

    /// <summary>ID = version ID * 10 + position of the component.</summary>
    public static object[] MarkSchemeComponents { get; } = DepartmentRows.SelectMany((_, department) => SchemeRows.SelectMany((row, position) =>
        row.Components.Select((component, order) => (object)new
        {
            Id = SchemeId(department, position) * 10 + order + 1,
            MarkSchemeVersionId = SchemeId(department, position),
            ComponentType = component.Type,
            MaxMarks = component.Max,
            SortOrder = (byte)(order + 1),
            SeedDefaults.CreatedAt
        }))).ToArray();

    /// <summary>Friday and Saturday (ACA1, open point 4).</summary>
    public static object[] WeeklyHolidays { get; } =
    [
        new { Id = 1, DayOfWeek = DayOfWeek.Friday, EffectiveFrom = SeedEffectiveFrom, SeedDefaults.CreatedAt },
        new { Id = 2, DayOfWeek = DayOfWeek.Saturday, EffectiveFrom = SeedEffectiveFrom, SeedDefaults.CreatedAt }
    ];

    /// <summary>Version 1 for each department, with the ID of the department.</summary>
    public static object[] ClassPeriodSets { get; } = DepartmentRows.Select((_, department) => (object)new
    {
        Id = department + 1,
        DepartmentId = department + 1,
        VersionNo = 1,
        EffectiveFrom = SeedEffectiveFrom,
        IsCurrent = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    /// <summary>ID = (department - 1) * 13 + position of the period.</summary>
    public static object[] ClassPeriods { get; } = DepartmentRows.SelectMany((_, department) => PeriodRows.Select((row, position) => (object)new
    {
        Id = department * PeriodRows.Length + position + 1,
        ClassPeriodSetId = department + 1,
        PeriodType = row.Type,
        PeriodNo = row.No,
        StartTime = row.Start,
        EndTime = row.Start.AddMinutes(row.Type == ClassPeriodType.Theory ? 60 : 90),
        SeedDefaults.CreatedAt
    })).ToArray();

    /// <summary>Version 1 for each department, with the ID of the department (BR-12).</summary>
    public static object[] AttendanceScales { get; } = DepartmentRows.Select((_, department) => (object)new
    {
        Id = department + 1,
        DepartmentId = department + 1,
        VersionNo = 1,
        EffectiveFrom = SeedEffectiveFrom,
        MaximumMarks = 10m,
        IsCurrent = true,
        SeedDefaults.CreatedAt
    }).ToArray();

    /// <summary>ID = (department - 1) * 8 + position of the band.</summary>
    public static object[] AttendanceScaleBands { get; } = DepartmentRows.SelectMany((_, department) => BandRows.Select((row, position) => (object)new
    {
        Id = department * BandRows.Length + position + 1,
        AttendanceScaleId = department + 1,
        row.LowerBound,
        row.Marks,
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

    private static int SchemeId(int department, int position) => department * SchemeRows.Length + position + 1;
}
