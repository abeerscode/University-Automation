using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Net.Http.Headers;

namespace UA.Web.UI.Tests.Common;

/// <summary>One browser: it keeps its cookies, comes from one network address and follows no redirect by itself.</summary>
public sealed partial class Visitor(HttpClient client)
{
    public const string SessionCookie = "UAS.Auth";
    public const string PendingCookie = "UAS.PendingSignIn";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public Task<HttpResponseMessage> GetAsync(string path) => client.GetAsync(path, Cancellation);

    /// <summary>Opens the page, fills in its form as a person would, and sends it with what the page filled in already.</summary>
    public Task<HttpResponseMessage> SubmitAsync(string page, params (string Name, string Value)[] fields) =>
        SubmitToAsync(page, page, fields);

    /// <summary>As <see cref="SubmitAsync"/>, for a form that goes to another address than its page.</summary>
    public async Task<HttpResponseMessage> SubmitToAsync(string action, string page, params (string Name, string Value)[] fields)
    {
        var response = await GetAsync(page);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var form = FilledInFields(await response.Content.ReadAsStringAsync(Cancellation));
        foreach (var (name, value) in fields)
            form[name] = value;
        return await PostAsync(action, form);
    }

    /// <summary>Sends a form without opening the page first, so without its antiforgery token.</summary>
    public async Task<HttpResponseMessage> PostAsync(string path, IEnumerable<KeyValuePair<string, string>> form)
    {
        using var content = new FormUrlEncodedContent(form);
        return await client.PostAsync(path, content, Cancellation);
    }

    public Task<HttpResponseMessage> TypePasswordAsync(string userName, string password, string page = "/Account/Login") =>
        SubmitAsync(page, ("UserName", userName), ("Password", password));

    /// <summary>Signs in someone whose role needs no code.</summary>
    public async Task SignInAsync(Person person) =>
        Assert.Equal("/Dashboard", RedirectOf(await TypePasswordAsync(person.UserName, person.Password)));

    public async Task AssertSignedInAsync() => Assert.Equal(HttpStatusCode.OK, (await GetAsync("/Dashboard")).StatusCode);

    public async Task AssertSignedOutAsync() =>
        Assert.StartsWith("/Account/Login", RedirectOf(await GetAsync("/Dashboard")), StringComparison.Ordinal);

    /// <summary>The text of a page that must open.</summary>
    public async Task<string> ReadAsync(string page)
    {
        var response = await GetAsync(page);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{page}: {(int)response.StatusCode} {RedirectOf(response)}");
        return await TextOf(response);
    }

    public async Task AssertRefusedAsync(string page)
    {
        var response = await GetAsync(page);
        if (RedirectOf(response) is { } target)
            Assert.StartsWith("/Account/AccessDenied", target, StringComparison.Ordinal);
        else
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>Where the response sends the browser: path and query inside the site, or null when it is no redirect.</summary>
    public static string? RedirectOf(HttpResponseMessage response) => response.Headers.Location switch
    {
        null => null,
        { IsAbsoluteUri: true } url when url.GetLeftPart(UriPartial.Authority) != UasSite.Address => url.ToString(),
        { IsAbsoluteUri: true } url => url.PathAndQuery,
        var url => url.ToString()
    };

    /// <summary>The cookie that the response sets, or null.</summary>
    public static SetCookieHeaderValue? CookieOf(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(HeaderNames.SetCookie, out var values)
            ? SetCookieHeaderValue.ParseList([.. values]).FirstOrDefault(cookie => cookie.Name == name)
            : null;

    public static async Task<string> TextOf(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancellation));

    private static Dictionary<string, string> FilledInFields(string html)
    {
        var fields = new Dictionary<string, string>();
        foreach (var attributes in InputTag().Matches(html)
                     .Select(input => AttributePattern().Matches(input.Value)
                         .ToDictionary(a => a.Groups[1].Value, a => WebUtility.HtmlDecode(a.Groups[2].Value))))
            if (attributes.GetValueOrDefault("type") is not ("checkbox" or "radio" or "submit") && attributes.TryGetValue("name", out var name))
                fields[name] = attributes.GetValueOrDefault("value", "");
        return fields;
    }

    [GeneratedRegex("<input\\b[^>]*>")]
    private static partial Regex InputTag();

    [GeneratedRegex("([\\w-]+)=\"([^\"]*)\"")]
    private static partial Regex AttributePattern();
}

/// <summary>An account made for one test.</summary>
public sealed record Person(int Id, string UserName, string Email, string Password);
