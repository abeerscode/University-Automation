using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The dashboards and the sorted lists on a real database (UI-26, UI-30, UI-31, UI-40, FR-SEC-11).</summary>
public sealed class DashboardPageTests(DemoSite demo) : IClassFixture<DemoSite>
{
    [Fact]
    public async Task UI31_The_registrar_sees_the_students_of_the_university_and_what_to_do()
    {
        var page = await (await demo.SignInAsync(DemoPeople.Registrar)).ReadAsync("/Dashboard");

        Assert.All(["Students of the university", "Students per department", "CSE", "BBA", "Awaiting readmission", "Fill in the missing data of", "Latest notices"],
            text => Assert.Contains(text, page, StringComparison.Ordinal));
        Assert.DoesNotContain("Students per batch", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UI30_A_chairman_sees_the_batches_of_the_own_department()
    {
        var page = await (await demo.SignInAsync(DemoPeople.ChairmanOf("CSE"))).ReadAsync("/Dashboard");

        Assert.All(["Students of the department", "Students per batch", "To do"], text => Assert.Contains(text, page, StringComparison.Ordinal));
        Assert.DoesNotContain("Students per department", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Fill in the missing data", page, StringComparison.Ordinal);
        Assert.Matches("/Students/Records\\?Status=Active&DepartmentId=[0-9]+\"", page); // the same students as counted, also with a second role
    }

    [Fact]
    public async Task UI27_A_student_sees_the_own_things_to_do_and_no_counts_of_students()
    {
        var year = await YearAsync();
        var page = await (await demo.SignInAsync(DemoStudents.All.Single(s => s.Name == "Tonmoy Das").IdIn(year))).ReadAsync("/Dashboard");

        Assert.DoesNotContain("Active students", page, StringComparison.Ordinal);
        Assert.Contains("To do", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DemoPeople.Registrar, "/Students/Records", "id", "name", "batch", "status")]
    [InlineData(DemoPeople.Registrar, "/Faculty/Employees", "name", "reference", "status")]
    [InlineData(DemoPeople.Administrator, "/Administration/Users", "name", "user", "status")]
    public async Task UI40_The_database_sorts_every_list_in_both_directions(string person, string list, params string[] columns)
    {
        var visitor = await demo.SignInAsync(person);
        foreach (var column in columns)
        {
            var up = await visitor.ReadAsync($"{list}?sort={column}");
            var down = await visitor.ReadAsync($"{list}?sort={column}&dir=desc");
            Assert.Contains("aria-sort=\"ascending\"", up, StringComparison.Ordinal);
            Assert.Contains("aria-sort=\"descending\"", down, StringComparison.Ordinal);
        }
    }

    private async Task<int> YearAsync()
    {
        var page = await (await demo.SignInAsync(DemoPeople.Registrar)).ReadAsync("/Students/Records?Text=Tonmoy");
        var year = System.Text.RegularExpressions.Regex.Match(page, "/Students/Records/Details/([0-9]{2})").Groups[1].Value;
        return 2000 + int.Parse(year, System.Globalization.CultureInfo.InvariantCulture);
    }
}
