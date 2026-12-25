using System.Security.Claims;
using CrmApp.Models;
using CrmApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class UsersController(IIdentityClient identity) : Controller
{
    public async Task<IActionResult> Index() => View(await identity.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new UserForm());

    [HttpPost]
    public async Task<IActionResult> Create(UserForm f)
    {
        f.Id = 0;
        if (string.IsNullOrEmpty(f.Password)) ModelState.AddModelError(nameof(f.Password), "Password is required.");
        if (!ModelState.IsValid) return View("Form", f);
        var (ok, error, _) = await identity.CreateAsync(f.FullName, f.Email, f.Password!, f.Role, f.IsActive);
        if (!ok)
        {
            ModelState.AddModelError(nameof(f.Email), error!);
            return View("Form", f);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var u = await identity.GetByIdAsync(id);
        if (u is null) return NotFound();
        ViewData["Tokens"] = await identity.TokensForUserAsync(id);
        return View("Form", new UserForm { Id = u.Id, FullName = u.FullName, Email = u.Email, Role = u.Role, IsActive = u.IsActive });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UserForm f)
    {
        var user = await identity.GetByIdAsync(id);
        if (user is null) return NotFound();
        f.Id = id;
        // An administrator cannot lock themselves out.
        if (id.ToString() == User.FindFirstValue(ClaimTypes.NameIdentifier) && (!f.IsActive || f.Role != Roles.Admin))
            ModelState.AddModelError("", "You cannot deactivate or demote your own account.");
        if (!ModelState.IsValid)
        {
            ViewData["Tokens"] = await identity.TokensForUserAsync(id);
            return View("Form", f);
        }
        var (ok, error, _) = await identity.UpdateAsync(id, f.FullName, f.Email, f.Role, f.IsActive, f.Password);
        if (!ok)
        {
            ModelState.AddModelError(nameof(f.Email), error!);
            ViewData["Tokens"] = await identity.TokensForUserAsync(id);
            return View("Form", f);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> GenerateToken(int userId, string label)
    {
        if (await identity.GetByIdAsync(userId) is null) return NotFound();
        var result = await identity.GenerateTokenAsync(userId, label);
        TempData["NewToken"] = result.RawToken;
        return RedirectToAction(nameof(Edit), new { id = userId });
    }

    [HttpPost]
    public async Task<IActionResult> RevokeToken(int id, int userId)
    {
        await identity.RevokeTokenAsync(userId, id);
        return RedirectToAction(nameof(Edit), new { id = userId });
    }
}
