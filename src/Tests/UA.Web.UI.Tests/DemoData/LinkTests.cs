using System.Net;
using System.Text.RegularExpressions;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>
/// NFR-USE, SR-04: every page and file that a role reaches by links opens. One address of each shape is enough: /Finance/Ledgers/Details/7 stands for all ledgers.
/// </summary>
public sealed partial class LinkTests(DemoSite demo) : IClassFixture<DemoSite>
{
    private const int MaxPages = 400;

    [Theory]
    [InlineData(DemoPeople.Registrar)]
    [InlineData(DemoPeople.Controller)]
    [InlineData(DemoPeople.Administrator)]
    [InlineData("rafiqul.islam")] // Accountant
    [InlineData("nasrin.sultana")] // Examination office
    [InlineData("mahbubur.rahman")] // Chairman of CSE
    [InlineData("sadia.afrin")] // Coordinator of CSE
    [InlineData("ashraful.kabir")] // full-time teacher and committee chairman
    [InlineData("fahim.shahriar")] // part-time teacher
    [InlineData("farhana.yasmin")] // external examiner
    [InlineData("Tonmoy Das")]
    public async Task SR04_Every_link_that_a_role_sees_opens(string person)
    {
        var visitor = await demo.SignInAsync(person.Contains(' ', StringComparison.Ordinal) ? await StudentIdOfAsync(person) : person);
        var waiting = new Queue<(string Address, string From)>([("/Dashboard", "")]);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ShapeOf("/Dashboard") };
        var broken = new List<string>();
        var opened = 0;
        while (waiting.TryDequeue(out var next) && opened++ < MaxPages)
        {
            var response = await visitor.GetAsync(next.Address);
            if (response.StatusCode is HttpStatusCode.Redirect && response.Headers.Location is { } target && !target.OriginalString.Contains("/Account/AccessDenied", StringComparison.Ordinal))
                continue;
            if (response.StatusCode != HttpStatusCode.OK)
            {
                broken.Add($"{(int)response.StatusCode} {next.Address} (link on {next.From})");
                continue;
            }

            if (response.Content.Headers.ContentType?.MediaType != "text/html")
                continue;
            var page = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            foreach (Match link in Link().Matches(page))
            {
                var address = WebUtility.HtmlDecode(link.Groups[1].Value).Split('#')[0];
                if (address.StartsWith('?'))
                    address = next.Address.Split('?')[0] + address;
                if (address.StartsWith('/') && !address.StartsWith("/Account/Log", StringComparison.OrdinalIgnoreCase) && !Asset().IsMatch(address) && seen.Add(ShapeOf(address)))
                    waiting.Enqueue((address, next.Address));
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{person}: {opened} pages");
        Assert.True(broken.Count == 0, string.Join(Environment.NewLine, broken));
        Assert.True(opened < MaxPages, "There are more pages than the limit of this test.");
        Assert.True(opened > 5, "The menu has no links.");
    }

    private async Task<string> StudentIdOfAsync(string name)
    {
        var page = await (await demo.SignInAsync(DemoPeople.Registrar)).ReadAsync($"/Students/Records?text={Uri.EscapeDataString(name)}");
        return StudentId().Match(page).Value;
    }

    /// <summary>The address without its numbers, and only the names in the query.</summary>
    private static string ShapeOf(string address)
    {
        var parts = address.Split('?', 2);
        var names = parts.Length == 1 ? "" : string.Join('&', parts[1].Split('&').Select(p => p.Split('=')[0]).Order(StringComparer.OrdinalIgnoreCase));
        return $"{Number().Replace(parts[0], "#")}?{names}";
    }

    [GeneratedRegex("""<a\b[^>]*?\bhref="([^"]+)"[^>]*>""", RegexOptions.IgnoreCase)]
    private static partial Regex Link();

    [GeneratedRegex(@"\.(css|js|png|svg|ico|woff2?)(\?|$)|^/(lib|css|js)/", RegexOptions.IgnoreCase)]
    private static partial Regex Asset();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Number();

    [GeneratedRegex(@"\b\d{8}\b")]
    private static partial Regex StudentId();
}
