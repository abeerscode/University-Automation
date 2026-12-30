using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>The pages of registration, teaching, examinations and finance on a real database: who opens what, and one round of each central step.</summary>
public sealed partial class ModulePageTests(DemoSite demo) : IClassFixture<DemoSite>
{
    private const string Accountant = "rafiqul.islam";
    private const string ExamOffice = "nasrin.sultana";
    private const string FullTimeTeacher = "ashraful.kabir";
    private const string PartTimeTeacher = "fahim.shahriar";
    private const string ExternalExaminer = "farhana.yasmin";
    private static readonly string Chairman = DemoPeople.ChairmanOf("CSE");
    private static readonly string Coordinator = DemoPeople.CoordinatorOf("CSE");

    /// <summary>Every page of the menu that came with the academic, faculty, examination and finance groups.</summary>
    private static readonly (string Page, string[] Opens, string[] Refused)[] Pages =
    [
        ("/Academics/Registrations", [DemoPeople.Registrar, Chairman], [FullTimeTeacher, Accountant]),
        ("/Academics/Week", [Chairman, FullTimeTeacher], [Accountant, ExternalExaminer]),
        ("/Academics/Routines", [Coordinator], [DemoPeople.Registrar, FullTimeTeacher]),
        ("/Academics/Attendance", [Chairman, DemoPeople.Controller], [FullTimeTeacher, Accountant]),
        ("/Academics/ExcusedAbsences", [Coordinator, Chairman], [DemoPeople.Registrar, FullTimeTeacher]),
        ("/Academics/AttendanceScales", [Chairman], [Coordinator]),
        ("/Academics/ClassPeriods", [Chairman], [Coordinator]),
        ("/Academics/MyOfferings", [FullTimeTeacher, PartTimeTeacher], [DemoPeople.Registrar, ExternalExaminer]),
        ("/Academics/MyClasses", [FullTimeTeacher], [DemoPeople.Registrar]),
        ("/Faculty/OfferingTeachers", [Coordinator], [DemoPeople.Registrar, FullTimeTeacher]),
        ("/Faculty/Mentors", [Coordinator, Chairman], [DemoPeople.Registrar]),
        ("/Faculty/Load", [Chairman, DemoPeople.Registrar], [FullTimeTeacher]),
        ("/Faculty/ExternalExaminers", [ExamOffice, DemoPeople.Controller], [Chairman, ExternalExaminer]),
        ("/Examinations/Events", [DemoPeople.Controller, Coordinator], [Accountant, ExternalExaminer]),
        ("/Examinations/Events/Create", [DemoPeople.Controller], [ExamOffice, Chairman]),
        ("/Examinations/EntryForms", [ExamOffice, Coordinator], [DemoPeople.Registrar, FullTimeTeacher]),
        ("/Examinations/Committees", [Chairman, DemoPeople.Controller], [DemoPeople.Registrar, ExternalExaminer]),
        ("/Examinations/GradingScales", [DemoPeople.Controller], [Chairman]),
        ("/Examinations/MyDuties", [ExternalExaminer, FullTimeTeacher], [Accountant]),
        ("/Finance/Ledgers", [Accountant], [Chairman, DemoPeople.Registrar]),
        ("/Finance/Refunds", [Accountant], [Chairman]),
        ("/Finance/Reconciliation", [Accountant], [DemoPeople.Administrator]),
        ("/Finance/Collection", [Accountant], [Chairman]),
        ("/Finance/Dues", [Accountant, Chairman], [Coordinator]),
        ("/Finance/Waivers", [Accountant, DemoPeople.Registrar], [Chairman]),
        ("/Finance/Fees", [Accountant, DemoPeople.Registrar], [Chairman, FullTimeTeacher])
    ];

    /// <summary>The pages in which a student sees the own data.</summary>
    private static readonly string[] StudentPages =
        ["/Academics/MyRegistration", "/Academics/MyRoutine", "/Academics/MyAttendance", "/Examinations/MyEntryForm", "/Finance/MyFees"];

    [Fact]
    public async Task SR04_Each_page_opens_for_its_roles_and_for_nobody_else()
    {
        foreach (var (page, opens, refused) in Pages)
        {
            foreach (var person in opens)
                await (await demo.SignInAsync(person)).ReadAsync(page);
            foreach (var person in refused)
                await (await demo.SignInAsync(person)).AssertRefusedAsync(page);
        }
    }

    [Fact]
    public async Task FRSTU15_A_student_opens_the_own_pages_and_no_page_of_an_office()
    {
        var student = await SignInStudentAsync("Tonmoy Das");
        foreach (var page in StudentPages)
        {
            await student.ReadAsync(page);
            await (await demo.SignInAsync(DemoPeople.Registrar)).AssertRefusedAsync(page);
        }

        foreach (var (page, _, _) in Pages)
            await student.AssertRefusedAsync(page);
    }

    [Fact]
    public async Task FRFIN06_The_accountant_records_a_bank_slip_once_and_takes_a_wrong_one_back()
    {
        var accountant = await demo.SignInAsync(Accountant);
        var id = await IdOfAsync("Rifat Mahmud");
        var (ledger, form) = ($"/Finance/Ledgers/Details/{id}", $"/Finance/Ledgers/Deposit/{id}");
        var today = Today();

        await AssertSavedAsync(await accountant.SubmitToAsync("/Finance/Ledgers/Deposit", form, ("BankSlipNumber", "BB-TEST-1"), ("Amount", "9000"), ("PaidOn", today)));
        var page = await accountant.ReadAsync(ledger);
        Assert.All(["BB-TEST-1", "9,000.00", "Credit"], text => Assert.Contains(text, page, StringComparison.Ordinal));

        var again = await accountant.SubmitToAsync("/Finance/Ledgers/Deposit", form, ("BankSlipNumber", "BB-TEST-1"), ("Amount", "9000"), ("PaidOn", today));
        Assert.Null(Visitor.RedirectOf(again));
        Assert.Contains("BB-TEST-1", await Visitor.TextOf(again), StringComparison.Ordinal);

        var paymentId = PaymentOf().Match(page[page.IndexOf("BB-TEST-1", StringComparison.Ordinal)..]).Groups[1].Value;
        var refund = await accountant.SubmitToAsync("/Finance/Ledgers/Refund", $"/Finance/Ledgers/Refund/{id}?paymentId={paymentId}",
            ("Amount", "100"), ("Reason", "Test"), ("Method", "BankTransfer"), ("AccountReference", "Invented 1"), ("ApprovalReference", "ACC-REF-2027-9999"));
        Assert.Null(Visitor.RedirectOf(refund)); // BR-40: no money goes back without an approval
        Assert.Contains("ACC-REF-2027-9999", await Visitor.TextOf(refund), StringComparison.Ordinal);

        await AssertSavedAsync(await accountant.SubmitToAsync("/Finance/Ledgers/Reverse", $"/Finance/Ledgers/Reverse/{id}?paymentId={paymentId}", ("Reason", "Slip of another student")));
        page = await accountant.ReadAsync(ledger);
        Assert.All(["Reversed", "Slip of another student", "BB-TEST-1"], text => Assert.Contains(text, page, StringComparison.Ordinal)); // BR-42: both stay
    }

    [Fact]
    public async Task FRFIN05_A_student_pays_a_due_online_and_only_this_student_gets_the_receipt()
    {
        var student = await SignInStudentAsync("Shuvo Mondal");
        var fees = await student.ReadAsync("/Finance/MyFees");
        var due = DueBox().Match(fees).Groups[1].Value;
        Assert.NotEmpty(due);
        var pay = $"/Finance/MyFees/Pay?dueIds={due}";

        var tampered = await student.SubmitToAsync("/Finance/MyFees/Pay", pay, ("Total", "1"));
        Assert.DoesNotContain("TestGateway", Visitor.RedirectOf(tampered) ?? "", StringComparison.Ordinal);

        var gateway = Visitor.RedirectOf(await student.SubmitToAsync("/Finance/MyFees/Pay", pay));
        Assert.Contains("TestGateway", gateway, StringComparison.Ordinal);
        var answer = Visitor.RedirectOf(await student.SubmitAsync(gateway!, ("choice", "Paid")))!;
        var result = await student.ReadAsync(answer);
        Assert.Contains("Your payment is recorded", result, StringComparison.Ordinal);

        var receipt = ReceiptLink().Match(result).Value;
        var file = await student.GetAsync(receipt);
        Assert.Equal("application/pdf", file.Content.Headers.ContentType?.MediaType);
        Assert.NotEqual(HttpStatusCode.OK, (await (await SignInStudentAsync("Tonmoy Das")).GetAsync(receipt)).StatusCode);
        Assert.DoesNotContain($"value=\"{due}\"", await student.ReadAsync("/Finance/MyFees"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR04_A_chairman_sees_the_dues_of_the_own_department_only()
    {
        var page = await (await demo.SignInAsync(DemoPeople.ChairmanOf("CIVIL"))).ReadAsync("/Finance/Dues");

        Assert.DoesNotContain("Labiba Noor", page, StringComparison.Ordinal); // English, with an opening balance
        Assert.Contains("Labiba Noor", await (await demo.SignInAsync(Accountant)).ReadAsync("/Finance/Dues"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FRFIN01_The_amount_of_a_fee_needs_an_approval()
    {
        var accountant = await demo.SignInAsync(Accountant);
        var fee = FeeLink().Match(await accountant.ReadAsync("/Finance/Fees")).Value;
        Assert.NotEmpty(fee);
        var form = fee.Replace("/Details/", "/SetRate/", StringComparison.Ordinal);

        await accountant.ReadAsync(form);
        var refused = await accountant.SubmitToAsync("/Finance/Fees/SetRate", form, ("Amount", "3000"), ("ApprovalReference", "SYN-FEE-2027-9999"));
        Assert.Null(Visitor.RedirectOf(refused));
        await (await demo.SignInAsync(DemoPeople.Registrar)).AssertRefusedAsync(form); // sees the fees, and sets none
    }

    [Fact]
    public async Task FRFAC02_A_part_time_teacher_reads_the_own_class_list_and_exports_nothing()
    {
        var partTime = await demo.SignInAsync(PartTimeTeacher);
        var list = ClassList().Match(await partTime.ReadAsync("/Academics/MyOfferings")).Value;
        Assert.NotEmpty(list);

        Assert.DoesNotContain("name=\"format\"", await partTime.ReadAsync(list), StringComparison.Ordinal);
        var export = await partTime.SubmitToAsync("/Academics/ClassLists/Export", list, ("offeringId", list.Split('/')[^1]), ("format", "Xlsx"));
        Assert.NotEqual(HttpStatusCode.OK, export.StatusCode);
        await (await demo.SignInAsync("ziaul.haque")).AssertRefusedAsync(list); // a teacher of BBA
        await (await demo.SignInAsync(Chairman)).ReadAsync(list);
    }

    [Fact]
    public async Task FRFAC06_An_external_examiner_opens_only_the_own_committees()
    {
        var examiner = await demo.SignInAsync(ExternalExaminer);
        var committee = Committee().Match(await examiner.ReadAsync("/Examinations/MyDuties")).Value;
        Assert.NotEmpty(committee);

        Assert.Contains("Dr. Farhana Yasmin", await examiner.ReadAsync(committee), StringComparison.Ordinal);
        await (await demo.SignInAsync("mosharraf.hossain")).AssertRefusedAsync(committee); // sits in the committee of BBA
        await (await demo.SignInAsync(DemoPeople.ChairmanOf("BBA"))).AssertRefusedAsync(committee);
        foreach (var page in new[] { "/Students/Records", "/Academics/MyOfferings", "/Faculty/Employees" })
            await examiner.AssertRefusedAsync(page);
    }

    [Fact]
    public async Task FREXM03_Only_the_chairman_of_the_committee_assigns_duties()
    {
        var chairman = await demo.SignInAsync(FullTimeTeacher);
        var committee = Committee().Match(await chairman.ReadAsync("/Examinations/MyDuties")).Value.Split('/')[^1];

        await chairman.ReadAsync($"/Examinations/Duties/Assign/{committee}?type=Tabulator");
        await (await demo.SignInAsync(Chairman)).AssertRefusedAsync($"/Examinations/Duties/Assign/{committee}?type=Tabulator"); // Chairman of the department, a member here
        await (await demo.SignInAsync(DemoPeople.ChairmanOf("BBA"))).AssertRefusedAsync($"/Examinations/Duties/Assign/{committee}?type=Tabulator"); // chairs another committee
    }

    [Fact]
    public async Task BR18_The_controller_cannot_save_a_scale_that_does_not_fall()
    {
        var controller = await demo.SignInAsync(DemoPeople.Controller);
        var form = Regex.Match(await controller.ReadAsync("/Examinations/GradingScales"), "/Examinations/GradingScales/Edit/[0-9]+").Value;

        var refused = await controller.SubmitAsync(form, ("Grades[1].LowerBound", "85"), ("Reason", "Test"), ("ApprovalReference", "COE-PAR-2027-9999"));

        Assert.Null(Visitor.RedirectOf(refused));
        Assert.Contains("A+ must start at more marks than A", await Visitor.TextOf(refused), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SR04_The_lists_of_entry_forms_and_registrations_stay_in_the_department()
    {
        var bba = await demo.SignInAsync(DemoPeople.ChairmanOf("BBA"));
        foreach (var list in new[] { "/Examinations/EntryForms", "/Academics/Registrations", "/Academics/Attendance" })
            Assert.DoesNotContain("Arnob Saha", await bba.ReadAsync(list), StringComparison.Ordinal); // CSE
    }

    private async Task<Visitor> SignInStudentAsync(string name) => await demo.SignInAsync(await IdOfAsync(name));

    private async Task<string> IdOfAsync(string name)
    {
        var page = await (await demo.SignInAsync(DemoPeople.Registrar)).ReadAsync($"/Students/Records?Text={Uri.EscapeDataString(name)}");
        return StudentLink().Match(page).Groups[1].Value;
    }

    private static string Today() => new UA.Framework.Time.DhakaClock().Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static async Task AssertSavedAsync(HttpResponseMessage response) =>
        Assert.True(Visitor.RedirectOf(response) is not null, $"Not saved: {(int)response.StatusCode} {Regex.Replace(await Visitor.TextOf(response), "<[^>]*>|\\s+", " ")}");

    [GeneratedRegex("/Students/Records/Details/([0-9]{8})")]
    private static partial Regex StudentLink();

    [GeneratedRegex("name=\"dueIds\" value=\"([0-9]+)\"")]
    private static partial Regex DueBox();

    [GeneratedRegex("paymentId=([0-9]+)")]
    private static partial Regex PaymentOf();

    [GeneratedRegex("/Finance/MyFees/Receipt/[0-9]+")]
    private static partial Regex ReceiptLink();

    [GeneratedRegex("/Finance/Fees/Details/[0-9]+(\\?departmentId=[0-9]+)?")]
    private static partial Regex FeeLink();

    [GeneratedRegex("/Academics/ClassLists/Details/[0-9]+")]
    private static partial Regex ClassList();

    [GeneratedRegex("/Examinations/Committees/Details/[0-9]+")]
    private static partial Regex Committee();
}
