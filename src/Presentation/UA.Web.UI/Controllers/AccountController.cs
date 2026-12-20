using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UA.Facade.DTO.Administration;
using UA.Facade.Interface.Administration;
using UA.Framework.Time;
using UA.Web.UI.Infrastructure.RateLimiting;
using UA.Web.UI.Infrastructure.Security;
using UA.Web.UI.Models;
using UA.Web.UI.Models.Account;

namespace UA.Web.UI.Controllers;

/// <summary>Sign-in, sign-out and password reset (FR-SEC-01).</summary>
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountController(
    ISignInService signInService, IPasswordResetService passwordResetService, IClock clock) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost]
    [EnableRateLimiting(RateLimits.PerUserName)]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        var signedIn = await signInService.SignInAsync(new SignInRequest(model.UserName, model.Password), cancellationToken);
        var now = clock.Now;
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserPrincipal.Create(signedIn.User),
            new AuthenticationProperties { IssuedUtc = now, ExpiresUtc = now + signedIn.SessionTimeout });
        return Url.IsLocalUrl(model.ReturnUrl) ? LocalRedirect(model.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [EnableRateLimiting(RateLimits.PerUserName)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await passwordResetService.RequestAsync(model.UserName, cancellationToken);
        return RedirectToAction(nameof(ResetLinkSent));
    }

    [HttpGet]
    public IActionResult ResetLinkSent() => View("Message", new MessageViewModel(
        "Check your messages",
        "If this user name has an active account, a link to set a new password is on its way to the email address or mobile number of the account. The link works for 30 minutes. If nothing arrives, check the user name, or ask the System Administrator to check your contact data."));

    [HttpGet]
    public IActionResult ResetPassword(string? token) => View(new ResetPasswordViewModel { Token = token ?? "" });

    [HttpPost]
    [EnableRateLimiting(RateLimits.PerAddress)]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(model);

        await passwordResetService.ResetAsync(new ResetPasswordRequest(model.Token, model.NewPassword), cancellationToken);
        return RedirectToAction(nameof(PasswordChanged));
    }

    [HttpGet]
    public IActionResult PasswordChanged() => View();

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("Message", new MessageViewModel(
            "Access denied",
            "Your role does not allow this page. If you need it for your work, ask the System Administrator to check your roles."));
    }
}
