using System.Net;
using System.Text.RegularExpressions;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The student records on a real database, as three roles see them (FR-STU-01, FR-STU-02, FR-STU-17, NFR-PRV-01, NFR-PRV-02).</summary>
public sealed partial class StudentPageTests(DemoSite demo) : IClassFixture<DemoSite>
{
    private const string Records = "/Students/Records";

    private static DemoStudent Student(string name) => DemoStudents.All.Single(s => s.Name == name);

    [Fact]
    public async Task FRSTU17_The_registrar_finds_students_by_every_filter()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var year = await YearAsync(registrar);

        Assert.Equal([Student("Arnob Saha").IdIn(year)], await FindAsync(registrar, "Text=arnob"));
        Assert.Equal([Student("Rakib Uddin").IdIn(year)], await FindAsync(registrar, $"Text={Student("Rakib Uddin").IdIn(year)}"));
        Assert.Equal([Student("Fardin Khan").IdIn(year)], await FindAsync(registrar, "Status=Suspended"));
        Assert.Equal([Student("Nafisa Anjum").IdIn(year)], await FindAsync(registrar, $"Section=C&Batch={year}"));
        Assert.Empty(await FindAsync(registrar, $"Batch={year + 1}"));
        Assert.Contains(Student("Pritom Barua").IdIn(year), await FindAsync(registrar, "Text=pritom&OnlyWithGaps=true"));
        Assert.Contains("Expected back", await ReadAsync(registrar, $"{Records}?Status=AwaitingReadmission"), StringComparison.Ordinal);

        var semester = SemesterOption().Match(await ReadAsync(registrar, Records)).Groups[1].Value;
        Assert.Equal(HttpStatusCode.OK, (await registrar.GetAsync($"{Records}?YearSemester={semester}")).StatusCode);
    }

    [Fact]
    public async Task FRSTU01_The_registrar_opens_the_whole_record_and_every_form()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var student = Student(DemoStudents.Corrected);
        var id = student.IdIn(await YearAsync(registrar));

        var profile = await ReadAsync(registrar, $"{Records}/Details/{id}");
        Assert.Contains(student.Bangla, profile, StringComparison.Ordinal);
        Assert.Contains(student.Mother, profile, StringComparison.Ordinal);
        Assert.DoesNotContain(DemoStudents.MisspelledMother, profile, StringComparison.Ordinal);
        Assert.Contains("Mathematics", await ReadAsync(registrar, $"{Records}/Details/{id}?tab=exams"), StringComparison.Ordinal);
        var changes = await ReadAsync(registrar, $"{Records}/Details/{id}?tab=changes");
        Assert.All(["REG-RECO-", "Mother name", DemoStudents.MisspelledMother, student.Mother], text => Assert.Contains(text, changes, StringComparison.Ordinal));
        Assert.DoesNotContain("Physics", changes, StringComparison.Ordinal); // filled as a gap, so not part of the approved change
        await ReadAsync(registrar, $"{Records}/Details/{id}?tab=documents");
        await ReadAsync(registrar, $"{Records}/Details/{id}?tab=history");

        foreach (var form in new[]
                 {
                     $"Edit/{id}", $"Addresses/{id}", $"Contacts/{id}", $"IdentityNumber/{id}", $"Exam/{id}?level=SSC", $"Exam/{id}?level=HSC",
                     $"ChangePicture/{id}?picture=Photo", $"ChangePicture/{id}?picture=Signature", $"AddDocument/{id}"
                 })
            Assert.Contains(id, await ReadAsync(registrar, $"{Records}/{form}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task NFRPRV02_The_identity_number_shows_only_after_the_registrar_asks_for_it()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var student = Student("Tahsin Rahman");
        var year = await YearAsync(registrar);
        var page = $"{Records}/Details/{student.IdIn(year)}";
        var number = student.BirthRegistrationFor(year);

        Assert.DoesNotContain(number, await ReadAsync(registrar, page), StringComparison.Ordinal);
        var shown = await registrar.SubmitToAsync($"{Records}/ShowIdentityNumber/{student.IdIn(year)}", page);

        Assert.Contains(number, await Visitor.TextOf(shown), StringComparison.Ordinal);
        Assert.True(shown.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task FRSTU16_A_gap_is_filled_without_an_approval_and_a_change_needs_one()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var id = Student("Labiba Noor").IdIn(await YearAsync(registrar));
        var form = $"{Records}/Addresses/{id}";

        Assert.Equal($"{Records}/Details/{id}", Visitor.RedirectOf(await registrar.SubmitAsync(form,
            ("PresentAddress", "House 7, Road 3, Pabna"), ("PermanentAddress", Student("Labiba Noor").Home))));
        Assert.Contains("House 7, Road 3, Pabna", await ReadAsync(registrar, $"{Records}/Details/{id}"), StringComparison.Ordinal);

        var refused = await registrar.SubmitAsync(form, ("PresentAddress", "Another house"), ("PermanentAddress", Student("Labiba Noor").Home));
        Assert.Null(Visitor.RedirectOf(refused));
        Assert.Contains("approval", await Visitor.TextOf(refused), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SR04_The_accountant_sees_the_header_only_and_a_chairman_only_the_own_department()
    {
        var accountant = await demo.SignInAsync("rafiqul.islam");
        var student = Student("Tahsin Rahman");
        var year = await YearAsync(accountant);

        var header = await ReadAsync(accountant, $"{Records}/Details/{student.IdIn(year)}");
        Assert.Contains(student.Name, header, StringComparison.Ordinal);
        Assert.DoesNotContain(student.Mother, header, StringComparison.Ordinal);
        Assert.DoesNotContain(student.MobileOf(1), header, StringComparison.Ordinal);
        await AssertRefusedAsync(accountant, $"{Records}/Edit/{student.IdIn(year)}");

        var chairman = await demo.SignInAsync(DemoPeople.ChairmanOf("BBA"));
        var found = await FindAsync(chairman, "");
        Assert.Equal(DemoStudents.All.Where(s => s.Department == "BBA").Select(s => s.IdIn(year)).Order(), found.Order());
        await AssertRefusedAsync(chairman, $"{Records}/Details/{student.IdIn(year)}");

        var export = await chairman.SubmitToAsync($"{Records}/Export", Records, ("format", "Csv"));
        var file = await export.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Maliha Chowdhury", file, StringComparison.Ordinal);
        Assert.DoesNotContain(student.Name, file, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRSEC04_An_imported_student_signs_in_with_the_student_ID_and_sees_no_records()
    {
        var year = await YearAsync(await demo.SignInAsync(DemoPeople.Registrar));

        var student = await demo.SignInAsync(Student("Samira Haque").IdIn(year));

        await AssertRefusedAsync(student, Records);
    }

    private static async Task AssertRefusedAsync(Visitor visitor, string page)
    {
        var response = await visitor.GetAsync(page);
        if (Visitor.RedirectOf(response) is { } target)
            Assert.StartsWith("/Account/AccessDenied", target, StringComparison.Ordinal);
        else
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>The admission year of the demo students, from the first ID in the list.</summary>
    private static async Task<int> YearAsync(Visitor visitor) =>
        2000 + int.Parse((await FindAsync(visitor, ""))[0][..2], System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<List<string>> FindAsync(Visitor visitor, string filters) =>
        [.. StudentLink().Matches(await ReadAsync(visitor, $"{Records}?{filters}")).Select(m => m.Groups[1].Value)];

    private static async Task<string> ReadAsync(Visitor visitor, string page)
    {
        var response = await visitor.GetAsync(page);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{page}: {(int)response.StatusCode} {Visitor.RedirectOf(response)}");
        return await Visitor.TextOf(response);
    }

    [GeneratedRegex("/Students/Records/Details/([0-9]{8})\"")]
    private static partial Regex StudentLink();

    [GeneratedRegex("<option value=\"([1-4]-[12])\"")]
    private static partial Regex SemesterOption();
}
