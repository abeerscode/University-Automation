using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UA.Facade.Interface.Administration;
using UA.Web.UI.Models;

namespace UA.Web.UI.Controllers;

[AllowAnonymous]
public class HomeController(INoticeBoardService notices) : Controller
{
    private const int LatestNotices = 5;

    /// <summary>The home page of the website (UI-10): the black block, the quick links and the latest public notices.</summary>
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View((await notices.ListAsync(1, cancellationToken)).Items.Take(LatestNotices).ToList());

    public IActionResult Privacy()
    {
        return View();
    }

    // The pages of the public top menu and footer (UI-12, UI-20). Their content comes with the website module.
    // TODO FR-WEB-01, FR-WEB-07: about, departments and contact, edited by the website editors.
    public IActionResult About() => Placeholder("About");

    public IActionResult Departments() => Placeholder("Departments");

    public IActionResult Contact() => Placeholder("Contact");

    // TODO FR-WEB-04: the admission circular, deadlines and apply link.
    public IActionResult Admission() => Placeholder("Admission");

    // TODO FR-WEB-05: the search of an admission result.
    public IActionResult Results() => Placeholder("Results");

    /// <summary>Help for the portal, linked at the bottom of the side menu (UI-11).</summary>
    public IActionResult Help() => View();

    private ViewResult Placeholder(string title)
    {
        ViewData["Title"] = title;
        return View("Placeholder");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
