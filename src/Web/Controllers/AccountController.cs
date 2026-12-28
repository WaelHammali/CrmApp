using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CrmApp.Controllers;

public class AccountController(IIdentityClient identity) : Controller
{
    // First launch only: creates the first administrator.
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Setup() =>
        await identity.AnyAsync() ? RedirectToAction(nameof(Login)) : View(new SetupModel());

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Setup(SetupModel m)
    {
        if (!ModelState.IsValid) return View(m);
        if (await identity.AnyAsync()) return RedirectToAction(nameof(Login));
        await identity.CreateFirstAdminAsync(m.FullName, m.Email, m.Password);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Login() =>
        await identity.AnyAsync() ? View(new LoginModel()) : RedirectToAction(nameof(Setup));

    [AllowAnonymous, HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginModel m, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(m);
        var result = await identity.VerifyAsync(m.Email, m.Password);
        if (!result.Success || result.User is null)
        {
            ModelState.AddModelError("", "Wrong email or password.");
            return View(m);
        }
        await SignInAsync(result.User);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await identity.GetByIdAsync(id);
        if (user is null) return Challenge();
        var check = await identity.VerifyAsync(user.Email, m.Current);
        if (!check.Success)
        {
            ModelState.AddModelError(nameof(m.Current), "Current password is wrong.");
            return View(m);
        }
        var (ok, _, _) = await identity.UpdateAsync(user.Id, user.FullName, user.Email, user.Role, user.IsActive, m.New);
        if (!ok) return Challenge();
        var fresh = await identity.VerifyAsync(user.Email, m.New);
        await SignInAsync(fresh.User!);
        TempData["Message"] = "Password changed.";
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("stamp", user.PasswordStamp ?? "")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(new ClaimsPrincipal(identity));
    }
}
