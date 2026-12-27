using System.Net;
using Microsoft.Net.Http.Headers;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests;

/// <summary>Sign-in and the password link in the browser (FR-SEC-01, NFR-SEC-01).</summary>
public class SignInTests(UasSite site)
{
    [Fact]
    public async Task NFRSEC01_The_session_cookie_is_Secure_and_HttpOnly()
    {
        var person = await site.NewPersonAsync();

        var response = await site.NewVisitor().TypePasswordAsync(person.UserName, person.Password);

        Assert.Equal("/Dashboard", Visitor.RedirectOf(response));
        var cookie = Visitor.CookieOf(response, Visitor.SessionCookie);
        Assert.NotNull(cookie);
        Assert.True(cookie.Secure);
        Assert.True(cookie.HttpOnly);
        Assert.Equal(SameSiteMode.Lax, cookie.SameSite);
        Assert.Null(cookie.Expires); // it goes when the browser closes
    }

    [Fact]
    public async Task NFRSEC01_A_plain_http_address_goes_to_https()
    {
        var response = await site.NewVisitor(scheme: "http").GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal(Uri.UriSchemeHttps, response.Headers.Location?.Scheme);
    }

    [Fact]
    public async Task FRSEC01_A_wrong_password_opens_no_session_and_says_what_to_do()
    {
        var person = await site.NewPersonAsync();
        var visitor = site.NewVisitor();

        var response = await visitor.TypePasswordAsync(person.UserName, "Wrong-Password-1");

        Assert.Contains("The user name or password is wrong.", await Visitor.TextOf(response), StringComparison.Ordinal);
        Assert.Null(Visitor.CookieOf(response, Visitor.SessionCookie));
        await visitor.AssertSignedOutAsync();
    }

    [Fact]
    public async Task FRSEC01_Five_wrong_passwords_lock_the_account_for_15_minutes()
    {
        var person = await site.NewPersonAsync();
        for (var i = 0; i < 5; i++)
            await site.NewVisitor().TypePasswordAsync(person.UserName, "Wrong-Password-1");

        site.Time.Advance(TimeSpan.FromMinutes(14));
        var locked = await site.NewVisitor().TypePasswordAsync(person.UserName, person.Password);
        Assert.Contains("This account is locked", await Visitor.TextOf(locked), StringComparison.Ordinal);

        site.Time.Advance(TimeSpan.FromMinutes(1));
        await site.NewVisitor().SignInAsync(person);
    }

    [Theory]
    [InlineData("/MyAccount", "/MyAccount")]
    [InlineData("https://evil.example.com/", "/Dashboard")]
    public async Task FRSEC01_After_the_sign_in_only_a_page_of_this_site_is_opened(string returnUrl, string expected)
    {
        var person = await site.NewPersonAsync();

        var response = await site.NewVisitor().TypePasswordAsync(
            person.UserName, person.Password, $"/Account/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");

        Assert.Equal(expected, Visitor.RedirectOf(response));
    }

    [Fact]
    public async Task FRSEC01_A_form_without_its_antiforgery_token_is_refused()
    {
        var person = await site.NewPersonAsync();

        var response = await site.NewVisitor().PostAsync("/Account/Login", new Dictionary<string, string>
        {
            ["UserName"] = person.UserName,
            ["Password"] = person.Password
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(Visitor.CookieOf(response, Visitor.SessionCookie));
    }

    [Fact]
    public async Task FRSEC01_A_reset_link_works_once()
    {
        var person = await site.NewPersonAsync();
        var link = await AskForLinkAsync(person);

        Assert.Equal("/Account/PasswordChanged", Visitor.RedirectOf(await site.SetPasswordAsync(link, "Another-Horse-28")));
        await site.NewVisitor().SignInAsync(person with { Password = "Another-Horse-28" });

        var second = await site.SetPasswordAsync(link, "Third-Horse-2029");
        Assert.Contains("This link is not valid any more", await Visitor.TextOf(second), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(29, true)]
    [InlineData(30, false)]
    public async Task FRSEC01_A_reset_link_is_valid_for_30_minutes(int minutes, bool works)
    {
        var link = await AskForLinkAsync(await site.NewPersonAsync());
        site.Time.Advance(TimeSpan.FromMinutes(minutes));

        var response = await site.SetPasswordAsync(link, "Another-Horse-28");

        Assert.Equal(works ? "/Account/PasswordChanged" : null, Visitor.RedirectOf(response));
    }

    private async Task<string> AskForLinkAsync(Person person)
    {
        var response = await site.NewVisitor().SubmitAsync("/Account/ForgotPassword", ("UserName", person.UserName));
        Assert.Equal("/Account/ResetLinkSent", Visitor.RedirectOf(response));
        await site.SendMessagesAsync();
        return site.Outbox.LastLinkTo(person.Email);
    }
}
