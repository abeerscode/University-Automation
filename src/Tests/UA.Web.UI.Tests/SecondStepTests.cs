using Microsoft.Net.Http.Headers;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests;

/// <summary>The code after the password for the roles of FR-SEC-02.</summary>
public class SecondStepTests(UasSite site)
{
    [Fact]
    public async Task FRSEC02_The_password_alone_opens_no_page()
    {
        var (administrator, _) = await site.AdministratorAtSecondStepAsync();

        await administrator.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC02_The_right_code_opens_the_session()
    {
        var (administrator, code) = await site.AdministratorAtSecondStepAsync();

        var response = await administrator.SubmitAsync("/Account/Code", ("Code", code));

        Assert.Equal("/Dashboard", Visitor.RedirectOf(response));
        var cookie = Visitor.CookieOf(response, Visitor.SessionCookie);
        Assert.NotNull(cookie);
        Assert.True(cookie.Secure && cookie.HttpOnly);
        Assert.Equal(SameSiteMode.Lax, cookie.SameSite);
        Assert.Equal("", Visitor.CookieOf(response, Visitor.PendingCookie)?.Value); // the first step is over
        await administrator.AssertSignedInAsync();
    }

    [Fact]
    public async Task FRSEC02_A_wrong_code_opens_no_session()
    {
        var (administrator, code) = await site.AdministratorAtSecondStepAsync();

        var response = await administrator.SubmitAsync("/Account/Code", ("Code", code == "123456" ? "654321" : "123456"));

        Assert.Contains("This code is wrong.", await Visitor.TextOf(response), StringComparison.Ordinal);
        await administrator.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC02_A_code_works_for_10_minutes()
    {
        var (administrator, code) = await site.AdministratorAtSecondStepAsync();
        site.Time.Advance(TimeSpan.FromMinutes(10));

        var response = await administrator.SubmitAsync("/Account/Code", ("Code", code));

        Assert.Contains("No code is in force", await Visitor.TextOf(response), StringComparison.Ordinal);
        await administrator.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC02_The_second_step_closes_15_minutes_after_the_password()
    {
        var (administrator, _) = await site.AdministratorAtSecondStepAsync();
        site.Time.Advance(TimeSpan.FromMinutes(16));

        Assert.Equal("/Account/Login", Visitor.RedirectOf(await administrator.GetAsync("/Account/Code")));
    }

    [Fact]
    public async Task FRSEC02_The_code_page_needs_the_password_first() =>
        Assert.Equal("/Account/Login", Visitor.RedirectOf(await site.NewVisitor().GetAsync("/Account/Code")));
}
