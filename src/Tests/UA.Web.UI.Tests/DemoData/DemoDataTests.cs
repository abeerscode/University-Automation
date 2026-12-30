using Microsoft.Data.SqlClient;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The demo data of the development database (docs/architecture.md, section 6).</summary>
public sealed class DemoDataTests(UasSite site, ITestOutputHelper output)
{
    private const string PasswordVariable = "UAS_SAMPLE_PASSWORD";

    /// <summary>Runs with every test run, so that a new rule that the demo data breaks is noticed at once.</summary>
    [Fact]
    public async Task Demo_data_follows_the_rules_and_is_added_only_once()
    {
        var database = await DemoSite.DatabaseAsync(site);
        var first = await CountsAsync(database);
        await FillAsync(database, DemoSite.Password);

        Assert.All(Expected, table => Assert.True(first[table] > 0, $"{table} is empty."));
        Assert.Equal(first, await CountsAsync(database));
    }

    /// <summary>
    /// Only on request, never in a normal run: adds what is missing to the database of UNIVERSITYAUTOMATION_DB. The command is
    /// in CLAUDE.md.
    /// </summary>
    [Fact(Explicit = true)]
    public async Task Fill_the_development_database()
    {
        var database = site.DevelopmentDatabase
            ?? throw new InvalidOperationException("Set UNIVERSITYAUTOMATION_DB to the development database first.");
        DemoDataFiller.RequireLocal(database);
        var password = Environment.GetEnvironmentVariable(PasswordVariable)
            ?? throw new InvalidOperationException($"Set {PasswordVariable} to the password of the sample accounts, in .claude/settings.local.json.");
        await FillAsync(await site.NewDatabaseAsync("DemoDataTrial"), password); // a mistake shows here, before the real database is touched
        var before = await CountsAsync(database);
        await FillAsync(database, password);
        foreach (var (table, rows) in await CountsAsync(database))
            output.WriteLine($"{table}: {before[table]} -> {rows}");
    }

    [Theory]
    [InlineData("Server=db.example.edu.bd;Database=UniversityAutomationDb")]
    [InlineData("Server=tcp:10.0.0.5,1433;Database=UniversityAutomationDb")]
    [InlineData("Server=localhost.example.com;Database=UniversityAutomationDb")]
    public void Demo_data_never_goes_to_another_computer(string connectionString) =>
        Assert.Throws<InvalidOperationException>(() => DemoDataFiller.RequireLocal(connectionString));

    /// <summary>The tables that every demo database fills. A new feature with demo data adds its table.</summary>
    private static readonly string[] Expected =
    [
        "sec.UserAccount", "sec.UserRole", "sec.ApprovalRecord", "sec.ActingAppointment", "sec.Notice", "fac.Employee", "fac.Faculty",
        "fac.FacultyQualification", "fac.Staff", "fac.EmployeeStatusHistory", "fac.OfferingTeacher", "fac.OfferingTeacherDuty", "fac.MentorAssignment", "aca.CurriculumVersion", "aca.CurriculumCourse",
        "aca.CoursePrerequisite", "aca.CourseOutcome", "aca.CurriculumEquivalence", "aca.AcademicTerm", "aca.CalendarEvent", "aca.Batch",
        "aca.Section", "aca.Offering", "aca.Room",
        "sec.ImportBatch", "stu.Student", "stu.StudentStatusHistory", "stu.StudentPlacement", "stu.StudentPriorExam", "stu.StudentPriorExamSubject",
        "stu.StudentRecordChange",
        "aca.Registration", "aca.RegistrationCourse", "aca.ClassPeriodSet", "aca.ClassRoutine", "aca.RoutineSlot", "aca.ClassSession", "aca.AttendanceRecord", "aca.ExcusedAbsence",
        "fin.LedgerAccount", "fin.Due", "fin.Payment", "fin.Receipt", "fin.LedgerEntry", "fin.Refund", "fin.Waiver", "fin.GatewayPayment",
        "fac.ExternalExaminer", "exm.ExamEvent", "exm.ExamCommittee", "exm.ExamCommitteeMember", "exm.ExamCourse", "exm.ExamDuty", "exm.ExamSlot", "exm.ExamSitting", "exm.InCourseAssessment", "exm.InCourseMark", "exm.MakeUpTest"
    ];

    private static async Task FillAsync(string database, string password)
    {
        await using var filler = new DemoDataFiller(database, password, TestContext.Current.CancellationToken);
        await filler.FillAsync();
    }

    private static async Task<SortedDictionary<string, long>> CountsAsync(string database)
    {
        await using var connection = new SqlConnection(database);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.name + '.' + t.name, SUM(p.rows) FROM sys.tables t
            JOIN sys.schemas s ON s.schema_id = t.schema_id JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0, 1)
            GROUP BY s.name, t.name
            """;
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var counts = new SortedDictionary<string, long>(StringComparer.Ordinal);
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            counts[reader.GetString(0)] = reader.GetInt64(1);
        return counts;
    }
}
