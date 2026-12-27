using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests;

/// <summary>When an open session ends (FR-SEC-01, FR-SEC-04, FR-SEC-08; Q-06, Q-25).</summary>
public class SessionTests(UasSite site)
{
    [Fact]
    public async Task FRSEC01_A_session_ends_after_30_minutes_without_activity()
    {
        var visitor = await SignedInPersonAsync();

        site.Time.Advance(TimeSpan.FromMinutes(29));
        await visitor.AssertSignedInAsync(); // which is activity: the time starts again

        site.Time.Advance(TimeSpan.FromMinutes(29));
        await visitor.AssertSignedInAsync();

        site.Time.Advance(TimeSpan.FromMinutes(30));
        await visitor.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC01_A_session_ends_8_hours_after_the_sign_in_even_when_active()
    {
        var visitor = await SignedInPersonAsync();
        for (var minutes = 0; minutes < (8 * 60) - 20; minutes += 20)
        {
            site.Time.Advance(TimeSpan.FromMinutes(20));
            await visitor.AssertSignedInAsync();
        }

        site.Time.Advance(TimeSpan.FromMinutes(20));
        await visitor.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC08_A_shorter_timeout_also_holds_for_the_open_sessions()
    {
        var idle = await SignedInPersonAsync();
        var active = await SignedInPersonAsync();
        await ChangeTimeoutAsync("20");
        try
        {
            site.Time.Advance(TimeSpan.FromMinutes(19));
            await active.AssertSignedInAsync();

            site.Time.Advance(TimeSpan.FromMinutes(1));
            await idle.AssertSignedOutAsync(); // although its cookie was made for 30 minutes
            await active.AssertSignedInAsync();

            site.Time.Advance(TimeSpan.FromMinutes(20));
            await active.AssertSignedOutAsync();
        }
        finally
        {
            await ChangeTimeoutAsync("30");
        }
    }

    [Fact]
    public async Task FRSEC01_A_new_password_ends_the_open_sessions()
    {
        var person = await site.NewPersonAsync();
        var visitor = site.NewVisitor();
        await visitor.SignInAsync(person);
        await site.NewVisitor().SubmitAsync("/Account/ForgotPassword", ("UserName", person.UserName));
        await site.SendMessagesAsync();
        await visitor.AssertSignedInAsync(); // asking for a link changes nothing

        await site.SetPasswordAsync(site.Outbox.LastLinkTo(person.Email), "Another-Horse-28");

        await visitor.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC04_Deactivating_an_account_ends_its_open_sessions()
    {
        var person = await site.NewPersonAsync();
        var visitor = site.NewVisitor();
        await visitor.SignInAsync(person);

        var administrator = await site.SignedInAdministratorAsync();
        var response = await administrator.SubmitAsync($"/Administration/Users/Deactivate/{person.Id}", ("Reason", "Left the university"));

        Assert.Equal($"/Administration/Users/Details/{person.Id}", Visitor.RedirectOf(response));
        await visitor.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC01_Signing_out_ends_the_session()
    {
        var visitor = await SignedInPersonAsync();

        await visitor.SubmitToAsync("/Account/Logout", "/Dashboard");

        await visitor.AssertSignedOutAsync();
    }

    private async Task<Visitor> SignedInPersonAsync()
    {
        var visitor = site.NewVisitor();
        await visitor.SignInAsync(await site.NewPersonAsync());
        return visitor;
    }

    private async Task ChangeTimeoutAsync(string minutes)
    {
        var administrator = await site.SignedInAdministratorAsync();
        var list = await Visitor.TextOf(await administrator.GetAsync("/Administration/Parameters"));
        var link = System.Text.RegularExpressions.Regex.Match(list, "/Administration/Parameters/Details/([0-9]+)\">Session timeout without activity<");
        Assert.True(link.Success);
        var response = await administrator.SubmitAsync($"/Administration/Parameters/Change/{link.Groups[1].Value}", ("Value", minutes));
        Assert.Equal($"/Administration/Parameters/Details/{link.Groups[1].Value}", Visitor.RedirectOf(response));
    }
}
