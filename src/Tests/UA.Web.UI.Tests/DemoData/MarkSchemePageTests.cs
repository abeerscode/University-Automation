using System.Text.RegularExpressions;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The mark schemes on a real database, as a Chairman and as others see them (FR-EXM-11, BR-13 to BR-15).</summary>
public sealed partial class MarkSchemePageTests(DemoSite demo) : IClassFixture<DemoSite>
{
    private const string Schemes = "/Examinations/MarkSchemes";

    [Fact]
    public async Task FREXM11_A_chairman_changes_the_marks_for_the_next_semester()
    {
        var chairman = await demo.SignInAsync(DemoPeople.ChairmanOf("CSE"));
        var id = await FindAsync(chairman, "Sessional");
        Assert.Contains("Lab performance 40.00", await chairman.ReadAsync($"{Schemes}/Details/{id}"), StringComparison.Ordinal);

        var refused = await chairman.SubmitAsync($"{Schemes}/Change/{id}", ("Parts[1].MaxMarks", "45"));
        Assert.Null(Visitor.RedirectOf(refused));
        Assert.Contains("105.00", await Visitor.TextOf(refused), StringComparison.Ordinal);

        var saved = await chairman.SubmitAsync($"{Schemes}/Change/{id}", ("Parts[1].MaxMarks", "42.5"), ("Parts[2].MaxMarks", "47.5"), ("Parts[3].MaxMarks", ""));
        Assert.Equal($"{Schemes}/Details/{id}", Visitor.RedirectOf(saved));
        var details = await chairman.ReadAsync($"{Schemes}/Details/{id}");
        Assert.All(["Attendance 10.00, Lab performance 42.50, Final lab test 47.50", "Version 2", "upcoming", "Version 1", "in force"],
            text => Assert.Contains(text, details, StringComparison.Ordinal));

        // A second change before the start replaces the first one: only one version may start on a day.
        Assert.NotNull(Visitor.RedirectOf(await chairman.SubmitAsync($"{Schemes}/Change/{id}", ("Parts[1].MaxMarks", "45"), ("Parts[2].MaxMarks", "45"))));
        details = await chairman.ReadAsync($"{Schemes}/Details/{id}");
        Assert.Matches("Version 3, from [^,]+, upcoming", details);
        Assert.Matches("Version 2, from [^,]+, replaced", details);
    }

    [Fact]
    public async Task FREXM11_A_chairman_adds_a_scheme_and_switches_it_off()
    {
        var chairman = await demo.SignInAsync(DemoPeople.ChairmanOf("CSE"));
        Assert.Contains("Continue", await chairman.ReadAsync($"{Schemes}/Add"), StringComparison.Ordinal);

        var saved = await chairman.SubmitToAsync($"{Schemes}/Add", $"{Schemes}/Add?courseType=ProjectThesis",
            ("Name", "Capstone project"), ("Parts[0].MaxMarks", "50"), ("Parts[1].MaxMarks", "50"));
        var id = Visitor.RedirectOf(saved)!.Split('/')[^1];
        Assert.Equal(id, await FindAsync(chairman, "Capstone project"));

        Assert.NotNull(Visitor.RedirectOf(await chairman.SubmitAsync($"{Schemes}/Edit/{id}", ("IsActive", "false"))));
        Assert.Contains("Not for new curricula", await chairman.ReadAsync($"{Schemes}/Details/{id}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR04_Only_the_chairman_of_the_department_opens_its_schemes()
    {
        var id = await FindAsync(await demo.SignInAsync(DemoPeople.ChairmanOf("CSE")), "Theory");

        await (await demo.SignInAsync(DemoPeople.ChairmanOf("BBA"))).AssertRefusedAsync($"{Schemes}/Details/{id}");
        await (await demo.SignInAsync(DemoPeople.CoordinatorOf("CSE"))).AssertRefusedAsync(Schemes);
        await (await demo.SignInAsync(DemoPeople.Registrar)).AssertRefusedAsync(Schemes);
    }

    private static async Task<string> FindAsync(Visitor chairman, string name) =>
        SchemeLink().Matches(await chairman.ReadAsync(Schemes)).Single(m => m.Groups[2].Value == name).Groups[1].Value;

    [GeneratedRegex("/Examinations/MarkSchemes/Details/([0-9]+)\">([^<]+)<")]
    private static partial Regex SchemeLink();
}
