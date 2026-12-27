using System.Globalization;
using System.Net;
using UA.Framework.Security;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests;

/// <summary>
/// Q-12, Q-19 to Q-23 from the first page to the last, on the real database: only a body on the list orders an appointment,
/// and the list changes only with a decision of the Syndicate and a second System Administrator.
/// </summary>
public class AppointingAuthorityTests(UasSite site)
{
    private const string ListPage = "/Administration/AppointingAuthorities";
    private const string NewOrder = "/Administration/Approvals/Create";

    private string Today => DateOnly.FromDateTime(site.Time.GetUtcNow().ToOffset(TimeSpan.FromHours(6)).DateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    [Fact]
    public async Task Q22_A_change_of_the_list_counts_only_after_a_second_administrator_confirms_it()
    {
        // The one exception of Q-10: the first administrator records the order for the first Registrar.
        var first = await site.SignedInAdministratorAsync();
        var registrarPerson = await site.NewPersonAsync();
        await RecordOrderAsync(first, "SYN-ROLE-2027-0901", "ROLE", "SYN", registrarPerson, Roles.Registrar);
        await GiveRoleAsync(first, registrarPerson, Roles.Registrar, "SYN-ROLE-2027-0901");

        // The Registrar records the other papers: for a second administrator, and the decision on the list.
        var registrar = await site.SignedInWithCodeAsync(registrarPerson);
        var secondPerson = await site.NewPersonAsync();
        await RecordOrderAsync(registrar, "SYN-ROLE-2027-0902", "ROLE", "SYN", secondPerson, Roles.SystemAdministrator);
        await GiveRoleAsync(first, secondPerson, Roles.SystemAdministrator, "SYN-ROLE-2027-0902");
        var second = await site.SignedInWithCodeAsync(secondPerson);
        AssertDone(await SubmitOrderAsync(registrar, "SYN-AUTH-2027-0901", "AUTH", "SYN"));

        // The first list, before the change.
        var list = await Visitor.TextOf(await first.GetAsync(ListPage));
        Assert.Contains("Showing 1–14 of 14", list, StringComparison.Ordinal);
        var acting = await site.NewPersonAsync();
        Assert.Contains("The Academic Council may not order the appointment of acting Accountant. Only the Registrar or the Syndicate may.",
            await Visitor.TextOf(await SubmitOrderAsync(registrar, "AC-ACT-2027-0901", "ACT", "AC", acting, Roles.Accountant)), StringComparison.Ordinal);

        // Proposed by the first administrator: it does not count, and they cannot confirm it themselves.
        var proposed = await first.SubmitAsync($"{ListPage}/Create", ("Kind", "Acting"), ("RoleCode", Roles.Accountant), ("BodyCode", "AC"),
            ("ReferenceNo", "SYN-AUTH-2027-0901"), ("Reason", "Decided in the meeting"));
        var details = AssertDone(proposed);
        var id = details.Split('/')[^1];
        Assert.Contains("This entry does not count yet.", await Visitor.TextOf(await first.GetAsync(details)), StringComparison.Ordinal);
        Assert.Equal(details, Visitor.RedirectOf(await first.GetAsync($"{ListPage}/Decide/{id}")));
        Assert.Contains("may not order", await Visitor.TextOf(
            await SubmitOrderAsync(registrar, "AC-ACT-2027-0901", "ACT", "AC", acting, Roles.Accountant)), StringComparison.Ordinal);

        // Confirmed by the second: now the order is accepted and gives the appointment.
        Assert.Equal(details, AssertDone(await second.SubmitToAsync($"{ListPage}/Decide", $"{ListPage}/Decide/{id}", ("Confirm", "true"))));
        var confirmed = await Visitor.TextOf(await second.GetAsync(details));
        Assert.Contains("New entry confirmed", confirmed, StringComparison.Ordinal);
        Assert.Contains("In force", confirmed, StringComparison.Ordinal);
        AssertDone(await SubmitOrderAsync(registrar, "AC-ACT-2027-0901", "ACT", "AC", acting, Roles.Accountant));
        AssertDone(await first.SubmitAsync("/Administration/ActingAppointments/Create", ("UserName", acting.UserName), ("RoleCode", Roles.Accountant),
            ("StartDate", Today), ("EndDate", Today), ("ReferenceNo", "AC-ACT-2027-0901")));

        // The way back: ended by the second, withdrawn, ended again and confirmed by the first.
        await ProposeEndAsync(second, id);
        AssertDone(await second.SubmitToAsync($"{ListPage}/Withdraw", $"{ListPage}/Withdraw/{id}", ("Reason", "Too early")));
        await ProposeEndAsync(second, id);
        AssertDone(await first.SubmitToAsync($"{ListPage}/Decide", $"{ListPage}/Decide/{id}", ("Confirm", "true")));
        Assert.Contains("End of the entry confirmed", await Visitor.TextOf(await first.GetAsync(details)), StringComparison.Ordinal);
        Assert.Contains("Who may order appointments: end the Academic Council for acting Accountant, withdrawn",
            await Visitor.TextOf(await registrar.GetAsync(await FindDecisionAsync(registrar, "SYN-AUTH-2027-0901"))), StringComparison.Ordinal);

        // The council gives no new order, but the order behind the running appointment can still be corrected (BR-41).
        Assert.Contains("may not order", await Visitor.TextOf(
            await SubmitOrderAsync(registrar, "AC-ACT-2027-0902", "ACT", "AC", acting, Roles.Accountant)), StringComparison.Ordinal);
        var order = (await FindDecisionAsync(registrar, "AC-ACT-2027-0901")).Split('/')[^1];
        AssertDone(await registrar.SubmitToAsync("/Administration/Approvals/Correct", $"/Administration/Approvals/Correct/{order}",
            [("Reason", "Wrong subject"), .. OrderFields("AC-ACT-2027-0901", "ACT", "AC", acting, Roles.Accountant)]));
    }

    [Fact]
    public async Task Q21_Only_who_sees_user_accounts_opens_the_list()
    {
        var visitor = site.NewVisitor();
        await visitor.SignInAsync(await site.NewPersonAsync(Roles.WebsiteEditor));

        foreach (var page in new[] { ListPage, $"{ListPage}/Details/1", $"{ListPage}/Create", $"{ListPage}/End/4" })
            Assert.StartsWith("/Account/AccessDenied", Visitor.RedirectOf(await visitor.GetAsync(page)), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/Details/4")]
    [InlineData("/Create")]
    [InlineData("/End/4")]
    public async Task UI67_The_pages_open_for_the_administrator(string page) =>
        Assert.Equal(HttpStatusCode.OK, (await (await site.SignedInAdministratorAsync()).GetAsync(ListPage + page)).StatusCode);

    private static async Task ProposeEndAsync(Visitor administrator, string id) =>
        AssertDone(await administrator.SubmitToAsync($"{ListPage}/End", $"{ListPage}/End/{id}", ("ReferenceNo", "SYN-AUTH-2027-0901"), ("Reason", "Decided")));

    private static async Task GiveRoleAsync(Visitor administrator, Person person, string role, string order) =>
        AssertDone(await administrator.SubmitAsync($"/Administration/Users/AddRole/{person.Id}", ("Role.RoleCode", role), ("OrderReferenceNo", order)));

    private async Task RecordOrderAsync(Visitor recorder, string referenceNo, string type, string body, Person person, string role) =>
        AssertDone(await SubmitOrderAsync(recorder, referenceNo, type, body, person, role));

    private Task<HttpResponseMessage> SubmitOrderAsync(
        Visitor recorder, string referenceNo, string type, string body, Person? person = null, string role = "") =>
        recorder.SubmitAsync(NewOrder, OrderFields(referenceNo, type, body, person, role));

    private (string Name, string Value)[] OrderFields(string referenceNo, string type, string body, Person? person, string role) =>
    [
        ("TypeCode", type), ("BodyCode", body), ("Scope", "University"), ("ReferenceNo", referenceNo), ("DecisionDate", Today),
        ("Subject", "Order of the test"), ("Lines[0].UserName", person?.UserName ?? ""), ("Lines[0].RoleCode", role)
    ];

    /// <summary>The address of the record, from the list.</summary>
    private static async Task<string> FindDecisionAsync(Visitor reader, string referenceNo)
    {
        var list = await Visitor.TextOf(await reader.GetAsync($"/Administration/Approvals?text={referenceNo}"));
        var start = list.IndexOf("/Administration/Approvals/Details/", StringComparison.Ordinal);
        return list[start..list.IndexOf('"', start)];
    }

    /// <summary>The form was accepted: the site goes on to the next page.</summary>
    private static string AssertDone(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return Visitor.RedirectOf(response)!;
    }
}
