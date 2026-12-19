namespace UA.DataAccess.Data.Seed;

internal static class AcademicsSeed
{
    /// <summary>The four departments of Section 2.1.</summary>
    public static object[] Departments { get; } =
    [
        Department(1, "CSE", "01", "Computer Science and Engineering"),
        Department(2, "BBA", "02", "Business Administration"),
        Department(3, "CIVIL", "03", "Civil Engineering"),
        Department(4, "ENG", "04", "English")
    ];

    private static object Department(int id, string code, string idCode, string name) =>
        new { Id = id, Code = code, IdCode = idCode, Name = name, IsActive = true, SeedDefaults.CreatedAt };
}
