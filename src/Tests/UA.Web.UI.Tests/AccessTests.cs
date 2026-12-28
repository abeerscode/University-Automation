using System.Net;
using UA.Framework.Security;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests;

/// <summary>Pages by role, as the browser sees them (SR-04, FR-SEC-03). The scope inside a page is tested in the Facade.</summary>
public class AccessTests(UasSite site)
{
    private const string UsersPage = "/Administration/Users";

    [Theory]
    [InlineData("/")]
    [InlineData("/Notices")]
    [InlineData("/Account/Login")]
    [InlineData("/Account/ForgotPassword")]
    public async Task SR04_A_visitor_opens_the_public_pages(string page) =>
        Assert.Equal(HttpStatusCode.OK, (await site.NewVisitor().GetAsync(page)).StatusCode);

    [Theory]
    [InlineData("/Dashboard")]
    [InlineData("/MyAccount")]
    [InlineData(UsersPage)]
    [InlineData("/Academics/Programs")]
    [InlineData("/Faculty/Employees")]
    [InlineData("/Students/Records")]
    public async Task SR04_A_visitor_is_asked_to_sign_in_first(string page) =>
        Assert.Equal($"/Account/Login?ReturnUrl={Uri.EscapeDataString(page)}", Visitor.RedirectOf(await site.NewVisitor().GetAsync(page)));

    [Theory]
    [InlineData(null)]
    [InlineData(Roles.WebsiteEditor)]
    public async Task SR04_A_person_without_the_permission_is_refused(string? role)
    {
        var visitor = site.NewVisitor();
        await visitor.SignInAsync(await site.NewPersonAsync(role));

        var target = Visitor.RedirectOf(await visitor.GetAsync(UsersPage));

        Assert.StartsWith("/Account/AccessDenied", target, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync(target!)).StatusCode);
    }

    [Fact]
    public async Task SR04_The_role_with_the_permission_opens_the_page()
    {
        var administrator = await site.SignedInAdministratorAsync();

        Assert.Equal(HttpStatusCode.OK, (await administrator.GetAsync(UsersPage)).StatusCode);
    }
}
