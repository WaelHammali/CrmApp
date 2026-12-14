using System.Security.Claims;
using CrmApp.Data;
using CrmApp.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CrmApp.Controllers;

public class AccountController(UserRepository users, IPasswordHasher<User> hasher) : Controller
{
    // First launch only: creates the first administrator.
    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Setup() =>
        await users.AnyAsync() ? RedirectToAction(nameof(Login)) : View(new SetupModel());

    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Setup(SetupModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = new User { FullName = m.FullName, Email = m.Email };
        user.PasswordHash = hasher.HashPassword(user, m.Password);
        await users.AddFirstAdminAsync(user);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> Login() =>
        await users.AnyAsync() ? View(new LoginModel()) : RedirectToAction(nameof(Setup));

    [AllowAnonymous, HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginModel m, string? returnUrl)
    {
        if (!ModelState.IsValid) return View(m);
        var user = await users.GetByEmailAsync(m.Email);
        if (user is null || !user.IsActive ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, m.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Wrong email or password.");
            return View(m);
        }
        await SignInAsync(user);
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
        var user = await users.GetByIdAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        if (user is null) return Challenge();
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, m.Current) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(m.Current), "Current password is wrong.");
            return View(m);
        }
        user.PasswordHash = hasher.HashPassword(user, m.New);
        await users.UpdateAsync(user);
        await SignInAsync(user);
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
            new(ClaimTypes.Role, user.Role),
            new("stamp", user.PasswordHash[^16..])
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(new ClaimsPrincipal(identity));
    }
}
