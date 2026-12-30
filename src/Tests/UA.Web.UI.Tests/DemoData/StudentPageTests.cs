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

    [Fact]
    public async Task FRSTU16_A_student_changes_the_own_phone_and_addresses_only()
    {
        var own = Student("Tonmoy Das");
        var student = await demo.SignInAsync(own.IdIn(await YearAsync(await demo.SignInAsync(DemoPeople.Registrar))));
        const string page = "/Students/MyRecord";
        Assert.Contains(page, await ReadAsync(student, "/MyAccount"), StringComparison.Ordinal);
        Assert.Contains(own.Bangla, await ReadAsync(student, page), StringComparison.Ordinal);
        await ReadAsync(student, $"{page}/ChangePhoto");

        Assert.Equal(page, Visitor.RedirectOf(await student.SubmitAsync($"{page}/Addresses",
            ("PresentAddress", "House 12, Road 5, Sreemangal"), ("PermanentAddress", own.Home))));
        var refused = await student.SubmitAsync($"{page}/MobileNumber", ("MobileNumber", own.MobileOf(5)), ("Password", "not the password"));
        Assert.Contains("password is wrong", await Visitor.TextOf(refused), StringComparison.Ordinal);
        Assert.Equal(page, Visitor.RedirectOf(await student.SubmitAsync($"{page}/MobileNumber", ("MobileNumber", own.MobileOf(5)), ("Password", DemoSite.Password))));

        var after = await ReadAsync(student, page);
        Assert.Contains("House 12, Road 5, Sreemangal", after, StringComparison.Ordinal);
        Assert.Contains(own.MobileOf(5), after, StringComparison.Ordinal);
        await AssertRefusedAsync(await demo.SignInAsync(DemoPeople.Registrar), page); // no student
    }

    [Fact]
    public async Task FRSTU16_The_email_and_the_admission_change_only_on_an_approval()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var student = Student("Rakib Uddin");
        var id = student.IdIn(await YearAsync(registrar));
        var approval = await RecordAsync(registrar, "REG", "RECO", "9003", student.Name, departmentId: null);

        Assert.Equal($"{Records}/Details/{id}", Visitor.RedirectOf(await registrar.SubmitAsync($"{Records}/Admission/{id}",
            ("EarlierReadmissions", "1"), ("ApprovalReferenceNo", approval), ("Reason", "Readmitted once before this system"))));

        var administrator = await demo.SignInAsync(DemoPeople.Administrator);
        var account = AccountLink().Match(await ReadAsync(administrator, $"/Administration/Users?Text={id}")).Groups[1].Value;
        var form = $"/Administration/Users/Edit/{account}";
        var refused = await administrator.SubmitAsync(form, ("Email", "rakib.uddin@example.com"));
        Assert.Null(Visitor.RedirectOf(refused));
        Assert.Contains("needs a paper approval", await Visitor.TextOf(refused), StringComparison.Ordinal);
        Assert.NotNull(Visitor.RedirectOf(await administrator.SubmitAsync(form,
            ("Email", "rakib.uddin@example.com"), ("ApprovalReferenceNo", approval), ("ApprovalReason", "New mailbox"))));

        var changes = await ReadAsync(registrar, $"{Records}/Details/{id}?tab=changes");
        Assert.All(["Earlier readmissions", "Email", "New mailbox", approval], text => Assert.Contains(text, changes, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FRSTU03_The_registrar_changes_corrects_and_takes_back_a_status()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var student = Student("Tasfia Nawar");
        var id = student.IdIn(await YearAsync(registrar));
        var history = $"{Records}/Details/{id}?tab=history";
        var today = new UA.Framework.Time.DhakaClock().Today;
        var decision = await RecordAsync(registrar, "REG", "STAT", "9001", student.Name, departmentId: null);
        (string, string)[] suspension =
        [
            ("Status", "Suspended"), ("EffectiveDate", Iso(today)), ("SuspendedUntil", Iso(new DateOnly(today.Year + 1, 6, 30))), ("ReturnYear", Text(today.Year + 1)),
            ("ReturnSemester", "2"), ("ApprovalReferenceNo", decision), ("Reason", "Unfair means in a class test")
        ];

        var refused = await registrar.SubmitAsync($"{Records}/Status/{id}", [.. suspension, ("ReturnSemester", "1")]);
        Assert.Null(Visitor.RedirectOf(refused));
        Assert.Contains("cannot be back before", await Visitor.TextOf(refused), StringComparison.Ordinal);

        Assert.Equal(history, Visitor.RedirectOf(await registrar.SubmitAsync($"{Records}/Status/{id}", suspension)));
        Assert.Contains("Expected back", await ReadAsync(registrar, history), StringComparison.Ordinal);

        Assert.Equal(history, Visitor.RedirectOf(await registrar.SubmitAsync($"{Records}/CorrectStatus/{id}", ("SuspendedUntil", Iso(new DateOnly(today.Year + 1, 12, 31))),
            ("ReturnYear", Text(today.Year + 2)), ("ReturnSemester", "1"), ("ApprovalReferenceNo", decision), ("Reason", "The decision says December"))));
        Assert.Contains($"until 31 Dec {today.Year + 1}", await ReadAsync(registrar, history), StringComparison.Ordinal);

        Assert.Equal(history, Visitor.RedirectOf(await registrar.SubmitAsync($"{Records}/TakeBackStatus/{id}", ("ApprovalReferenceNo", decision), ("Reason", "Wrong student"))));
        Assert.Contains(id, await FindAsync(registrar, "Status=Active&Text=tasfia"));
        Assert.Contains("There is no status that you can take back", await ReadAsync(registrar, $"{Records}/TakeBackStatus/{id}"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRSTU06_The_coordinator_moves_a_student_and_corrects_the_date()
    {
        var registrar = await demo.SignInAsync(DemoPeople.Registrar);
        var student = Student("Rifat Mahmud");
        var id = student.IdIn(await YearAsync(registrar));
        await AssertRefusedAsync(registrar, $"{Records}/Section/{id}");

        var coordinator = await demo.SignInAsync(DemoPeople.CoordinatorOf("ENG"));
        await AssertRefusedAsync(coordinator, $"{Records}/Status/{id}");
        await AssertRefusedAsync(coordinator, $"{Records}/Section/{Student(DemoStudents.Moved).IdIn(await YearAsync(registrar))}"); // of another department
        var page = await ReadAsync(coordinator, $"{Records}/Section/{id}");
        var section = SectionOption().Match(page);
        var approval = await RecordAsync(registrar, "CHR", "SECT", "9001", student.Name, DepartmentOption().Match(await ReadAsync(registrar, "/Administration/Approvals/Create")).Groups[1].Value);
        var today = new UA.Framework.Time.DhakaClock().Today;
        var history = $"{Records}/Details/{id}?tab=history";

        Assert.Equal(history, Visitor.RedirectOf(await coordinator.SubmitAsync($"{Records}/Section/{id}",
            ("SectionId", section.Groups[1].Value), ("StartDate", Iso(today)), ("ApprovalReferenceNo", approval), ("Reason", "Laboratory group"))));
        Assert.Contains($"section {section.Groups[2].Value}", await ReadAsync(coordinator, history), StringComparison.Ordinal);

        var form = await ReadAsync(coordinator, $"{Records}/CorrectSection/{id}");
        Assert.Equal(history, Visitor.RedirectOf(await coordinator.SubmitAsync($"{Records}/CorrectSection/{id}",
            ("EntryId", EntryOption().Match(form).Groups[1].Value), ("StartDate", Iso(today.AddDays(-1))), ("ApprovalReferenceNo", approval), ("Reason", "One day earlier"))));
        Assert.Contains("a later entry replaces it", await ReadAsync(coordinator, history), StringComparison.Ordinal);
    }

    /// <summary>Records a paper decision on the page of the approval records.</summary>
    /// <returns>The reference number.</returns>
    private static async Task<string> RecordAsync(Visitor registrar, string body, string type, string number, string subject, string? departmentId)
    {
        var year = new UA.Framework.Time.DhakaClock().Today.Year;
        var referenceNo = $"{(departmentId is null ? body : "ENG")}-{type}-{year}-{number}";
        var saved = await registrar.SubmitAsync("/Administration/Approvals/Create", ("ReferenceNo", referenceNo), ("TypeCode", type), ("BodyCode", body),
            ("DepartmentId", departmentId ?? ""), ("DecisionDate", Iso(new UA.Framework.Time.DhakaClock().Today)), ("Subject", subject),
            ("Scope", departmentId is null ? "University" : ""));
        Assert.True(Visitor.RedirectOf(saved) is not null, await Visitor.TextOf(saved));
        return referenceNo;
    }

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static string Text(int number) => number.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static Task AssertRefusedAsync(Visitor visitor, string page) => visitor.AssertRefusedAsync(page);

    /// <summary>The admission year of the demo students, from the first ID in the list.</summary>
    private static async Task<int> YearAsync(Visitor visitor) =>
        2000 + int.Parse((await FindAsync(visitor, ""))[0][..2], System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<List<string>> FindAsync(Visitor visitor, string filters) =>
        [.. StudentLink().Matches(await ReadAsync(visitor, $"{Records}?{filters}")).Select(m => m.Groups[1].Value)];

    private static Task<string> ReadAsync(Visitor visitor, string page) => visitor.ReadAsync(page);

    [GeneratedRegex("/Students/Records/Details/([0-9]{8})\"")]
    private static partial Regex StudentLink();

    [GeneratedRegex("/Administration/Users/Details/([0-9]+)\"")]
    private static partial Regex AccountLink();

    [GeneratedRegex("<option value=\"([0-9]+)\">([A-Z]) \\(")]
    private static partial Regex SectionOption();

    [GeneratedRegex("<option value=\"([0-9]+)\">[^<]*\\(ENG\\)")]
    private static partial Regex DepartmentOption();

    [GeneratedRegex("<option value=\"([0-9]+)\">Section ")]
    private static partial Regex EntryOption();

    [GeneratedRegex("<option value=\"([1-4]-[12])\"")]
    private static partial Regex SemesterOption();
}
