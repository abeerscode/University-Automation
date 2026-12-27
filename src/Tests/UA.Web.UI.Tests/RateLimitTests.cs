using System.Net;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests;

/// <summary>
/// The limits of NFR-SEC-05 as ADR-0012 applies them. The limiter counts before the form is checked, so these tests send
/// forms without a token: they are refused as 400 until the limit answers 429. The limiter uses the real time.
/// </summary>
public class RateLimitTests(UasSite site)
{
    [Theory]
    [InlineData("/Account/Login")]
    [InlineData("/Account/ForgotPassword")]
    public async Task NFRSEC05_Ten_requests_a_minute_per_address_and_user_name(string page)
    {
        var address = site.NewAddress();
        await SendAsync(page, address, "somebody", times: 10, HttpStatusCode.BadRequest);

        await SendAsync(page, address, "somebody", times: 1, HttpStatusCode.TooManyRequests);
        await SendAsync(page, address, " SomeBody ", times: 1, HttpStatusCode.TooManyRequests); // the same name
        await SendAsync(page, address, "somebody.else", times: 1, HttpStatusCode.BadRequest); // the next person in the lab
        await SendAsync(page, site.NewAddress(), "somebody", times: 1, HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("/Account/ResetPassword")]
    [InlineData("/Account/Code")]
    [InlineData("/Account/SendNewCode")]
    public async Task NFRSEC05_Ten_requests_a_minute_per_address(string page)
    {
        var address = site.NewAddress();
        await SendAsync(page, address, "one", times: 10, HttpStatusCode.BadRequest);

        await SendAsync(page, address, "another", times: 1, HttpStatusCode.TooManyRequests); // a user name makes no difference
        await SendAsync(page, site.NewAddress(), "one", times: 1, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task NFRSEC05_Three_hundred_sign_ins_a_minute_per_address_for_all_user_names()
    {
        var address = site.NewAddress();
        for (var i = 0; i < 300; i++)
            await SendAsync("/Account/Login", address, $"student.{i}", times: 1, HttpStatusCode.BadRequest);

        await SendAsync("/Account/Login", address, "student.300", times: 1, HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task NFRSEC05_The_refusal_says_what_to_do_and_even_the_right_password_waits()
    {
        var person = await site.NewPersonAsync();
        var address = site.NewAddress();
        await SendAsync("/Account/Login", address, person.UserName, times: 10, HttpStatusCode.BadRequest);

        var response = await site.NewVisitor(address).TypePasswordAsync(person.UserName, person.Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Contains("Wait one minute and try again.", await Visitor.TextOf(response), StringComparison.Ordinal);
        Assert.Null(Visitor.CookieOf(response, Visitor.SessionCookie));
    }

    private async Task SendAsync(string page, string address, string userName, int times, HttpStatusCode expected)
    {
        var visitor = site.NewVisitor(address);
        for (var i = 0; i < times; i++)
            Assert.Equal(expected, (await visitor.PostAsync(page, new Dictionary<string, string> { ["UserName"] = userName })).StatusCode);
    }
}
